using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public sealed partial class ForestFoundationPlayTests
{
    [UnityTest]
    public IEnumerator ProductionCastsAndManualSwapsWithEveryCharactersEightCardsSurviveContinue()
    {
        foreach (string id in new[]{ "skeleton", "bardley", "dungeon_attender", "kobold_gunner" })
        {
            character.Dispose();
            character = CharacterSelectionSettings.UseTemporarySelection(id);
            SceneManager.LoadScene("Game");
            yield return Stable();
            var rt = RunUpgradeRuntime.Current;
            var kit = rt.Catalog.Upgrades.Where(c => c.IsWorkshopCard && c.RequiredPlayerId == id).ToArray();
            Assert.That(kit.Length, Is.EqualTo(8));
            foreach (var card in kit) Assert.That(rt.TryApply(card, Run.Waves.CurrentWave), Is.True, card.DisplayTitle);
            var general = rt.Catalog.Upgrades.Single(c => c.UpgradeId == "gentle-landing");
            Assert.That(rt.TryApply(general, Run.Waves.CurrentWave), Is.True);
            Run.Player.GetComponent<PlayerAbilityEnergy>().AddEnergy(100);
            var ability = Run.Player.GetComponent<PlayerAbilityController>();
            Assert.That(ability.TryActivate(), Is.True, id);
            yield return Until(() => Run.Continuation.CanCapture && !Run.Board.IsBusy, "cast settles");
            yield return Move();
            Assert.That(Run.Continuation.SaveNow(), Is.True, id);
            var saved = AccountProgression.Current.ActiveRun.checkpoint;
            int hp = saved.player.health, shield = saved.player.shield;
            Assert.That(saved.cards.Count, Is.EqualTo(9));
            Assert.That(Run.SuspendToMenu(),Is.True);
            yield return null;
            SceneManager.LoadScene("Game");
            yield return Until(() => Run != null && Run.Continuation != null && !Run.Continuation.IsRestoring &&
                RunUpgradeRuntime.Current?.GetStackCount(general) == 1, "restored expansion cards");
            Assert.That(Run.Player.CurrentHealth, Is.EqualTo(hp));
            Assert.That(Run.Player.CurrentShield, Is.EqualTo(shield));
            foreach (var card in kit) Assert.That(RunUpgradeRuntime.Current.GetStackCount(card), Is.EqualTo(1));
            Run.GetComponent<RunControlsUI>().Close();
            Assert.That(Run.ExitTo("MainMenu"), Is.True);
            yield return null;
            ResetPlayableProfile();
        }
    }
}
