using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public sealed partial class ForestFoundationPlayTests
{
    private const string AirEvidence = ".utmp/CourtAir/Review";
    private static string[] AirCharacters => Resources.LoadAll<PlayerDefinition>("Players")
        .Select(p => p.PlayerId).OrderBy(id => id).ToArray();

    private static IEnumerator AirViewport(int w, int h, bool inset = false)
    {
        typeof(GameplayPixelLayoutTests).GetMethod("SetGameViewSize", BindingFlags.Static | BindingFlags.NonPublic)
            .Invoke(null, new object[] { new Vector2Int(w,h) });
        yield return Until(() => Screen.width == w && Screen.height == h, "Court viewport");
        GameplayPixelLayoutController.ValidationSafeArea = inset ? new Rect(24, 96, w-48, h-216) : (Rect?)null;
        for (int i=0; i<8; i++) yield return null;
    }

    private static Rect AirBounds(Transform rect) => GameplayPixelLayoutController.ScreenRect((RectTransform)rect);
    private static Image[] AirBubbles(Transform air) => air.GetComponentsInChildren<Image>()
        .Where(image => image.name.StartsWith("Bubble", StringComparison.Ordinal) && image.name != "BubbleEmblem").ToArray();

    private static bool AirSettled(Transform air) => air.gameObject.activeInHierarchy &&
        air.Find("Face").localScale == Vector3.one &&
        AirBubbles(air).All(p => p.rectTransform.localScale == Vector3.one);

    [UnityTest] public IEnumerator CourtAirFitsPlayer([ValueSource(nameof(AirCharacters))] string id)
    {
        character.Dispose();
        character = CharacterSelectionSettings.UseTemporarySelection(id);
        yield return LaunchCourt("shellback_porter");
        Assert.AreEqual(id, Run.Player.Definition.PlayerId);
        yield return Move();
        var player = Object.FindFirstObjectByType<PlayerPanelUI>().transform;
        var air = player.Find("CourtAir");
        Assert.IsNotNull(air);
        Assert.IsFalse(air.gameObject.activeSelf);
        foreach (var size in new[]{new Vector2Int(360,640),new Vector2Int(720,1280),new Vector2Int(1080,2400)})
        {
            yield return AirViewport(size.x,size.y,size.y==2400);
            var gem = player.Find("PlayerAffinityGem");
            var body = player.Find("PlayerCharacter");
            var hp = player.Find("PlayerHPBarBackground");
            var before = new[]{AirBounds(gem),AirBounds(body),AirBounds(hp)};
            Run.Board.Aquatic.StartFlood(12,Run.MoveClock.Tick);
            yield return Until(()=>Object.FindFirstObjectByType<CourtFloodGraphic>().FillAmount>=1, "water covers the panel");
            yield return Until(()=>AirSettled(air), "AIR entrance finishes");
            Rect gauge = AirBounds(air);
            TestContext.WriteLine($"{id} at {size}: AIR {gauge}, player frame {AirBounds(player.parent)}, " +
                $"gem bottom {AirBounds(gem).yMin}, body top {AirBounds(body).yMax}, " +
                $"AIR scale {air.localScale.x}, canvas {air.GetComponentInParent<Canvas>().rootCanvas.scaleFactor}");
            Assert.Greater(AirBounds(gem).yMin,gauge.yMax, "gem clearance");
            Assert.Greater(gauge.yMin,AirBounds(body).yMax,"head clearance");
            Assert.Greater(gauge.xMin,AirBounds(player.parent).xMin+2);
            Assert.Less(gauge.xMax,AirBounds(player.parent).xMax-2);
            Assert.That(gauge.center.x,Is.EqualTo(AirBounds(player.parent).center.x).Within(1.5f));
            Assert.That(air.GetComponentsInChildren<Graphic>().All(g=>!g.raycastTarget));
            Assert.That(AirBubbles(air).Count(i=>i.sprite.name=="Full"),Is.EqualTo(AquaticEnvironmentState.AirCapacity));
            Assert.AreEqual(1,Object.FindObjectsByType<RectTransform>(FindObjectsSortMode.None).Count(r=>r.name=="CourtAir"));
            Assert.IsFalse(Object.FindObjectsByType<TMP_Text>(FindObjectsSortMode.None).Any(t=>t.text.IndexOf("TIDE",StringComparison.OrdinalIgnoreCase)>=0));
            if(id=="skeleton")
            {
                Directory.CreateDirectory(AirEvidence);
                ScreenCapture.CaptureScreenshot(Path.GetFullPath($"{AirEvidence}/Game-{size.x}x{size.y}.png"));
            }
            yield return new WaitForSeconds(.3f);
            Assert.That(Vector2.Distance(gauge.center,AirBounds(air).center),Is.LessThan(1.5f),"idle position");
            CollectionAssert.AreEqual(before,new[]{AirBounds(gem),AirBounds(body),AirBounds(hp)});
            foreach(var status in Resources.LoadAll<PlayerStatusDefinition>("PlayerStatuses"))
                Run.Player.Statuses.Apply(status,Run.Waves.ActiveEnemies[0]);
            yield return null; yield return null;
            var statuses=player.GetComponent<PlayerStatusPanel>().StatusRoot;
            Assert.IsTrue(statuses.gameObject.activeSelf);
            var badges=AirBounds(statuses);
            Assert.IsFalse(badges.Overlaps(gauge) || badges.Overlaps(AirBounds(gem)), "status buttons clear the gauge and affinity");
            Assert.Greater(badges.yMin,AirBounds(body).yMax,"status buttons stay above the character");
            Assert.LessOrEqual(badges.yMax,AirBounds(player.parent).yMax,"status buttons stay inside the frame");
            Assert.That(statuses.localScale.x,Is.GreaterThanOrEqualTo(.5f),"readable stacked statuses");
            Assert.That(Vector2.Distance(gauge.center,AirBounds(air).center),Is.LessThan(1.5f),"stable during status changes");
            Run.Player.Statuses.Clear();
            Run.Board.Aquatic.Drain(1);
            yield return null; yield return null;
            Assert.IsFalse(air.gameObject.activeSelf);
        }
    }

    [UnityTest] public IEnumerator CourtAirRecordsSpendWarningAndRefill()
    {
        yield return AirViewport(720,1280);
        yield return LaunchCourt("shellback_porter");
        yield return Move();
        var state=Run.Board.Aquatic;
        state.StartFlood(18,Run.MoveClock.Tick);
        state.air=2;
        yield return Until(()=>Object.FindFirstObjectByType<CourtFloodGraphic>().FillAmount>=1,"flooded");
        var air=GameObject.Find("CourtAir").transform;
        var pips=AirBubbles(air);
        var receipt=air.Find("Face/AirReturned").GetComponent<TMP_Text>();
        int previous=Time.captureFramerate;
        string key=PresentationPreferences.ReducedMotionKey;
        bool had=PlayerPrefs.HasKey(key);
        int motion=PlayerPrefs.GetInt(key);
        string dir=Path.GetFullPath(Path.Combine(AirEvidence,"Motion-"+Guid.NewGuid().ToString("N")));
        Directory.CreateDirectory(dir);
        try
        {
            PlayerPrefs.SetInt(key,0);
            Time.captureFramerate=12;
            int tick=Run.MoveClock.Tick, nextSwap=-1, finish=-1;
            bool warn=false,empty=false,gain=false;
            for(int frame=0;frame<180;frame++)
            {
                if(frame==8 || frame==nextSwap)
                {
                    PrepareSafeMove();
                    var board=Run.Board;
                    var gem=board.GetGem(safeMoveFrom.x,safeMoveFrom.y);
                    if(frame==nextSwap) state.bubbles.Add(gem.BoardIdentity);
                    board.StartCoroutine((IEnumerator)Call(board,"TrySwap",gem,board.GetGem(safeMoveTo.x,safeMoveTo.y)));
                }
                if(nextSwap<0 && Run.MoveClock.Tick==tick+1 && Run.Continuation.CanCapture && pips[0].sprite.name=="Low")
                {warn=true;nextSwap=frame+18;}
                empty |= pips.All(p=>p.sprite.name=="Empty");
                gain |= receipt.gameObject.activeSelf && receipt.text=="+2";
                if(finish<0 && gain && Run.MoveClock.Tick==tick+2 && Run.Continuation.CanCapture)finish=frame+8;
                ScreenCapture.CaptureScreenshot(Path.Combine(dir,$"{frame:D3}.png"));
                yield return null;
                if(frame==finish)break;
            }
            Assert.IsTrue(warn && empty && gain,"one AIR, zero AIR and +2 refill were shown in order");
            Assert.AreEqual(2,state.air);
            Assert.AreEqual(2,pips.Count(p=>p.sprite.name=="Full"));
            state.air=1;
            yield return null; yield return null;
            var initial=pips[0].color;
            yield return new WaitForSeconds(.4f);
            Assert.AreNotEqual(initial,pips[0].color,"low AIR pulses");
            var controls=Run.GetComponent<RunControlsUI>();
            controls.OpenSettings(); yield return null;
            initial=pips[0].color;
            yield return new WaitForSecondsRealtime(.3f);
            Assert.AreEqual(initial,pips[0].color,"pause freezes pulse");
            controls.Close();
            PlayerPrefs.SetInt(key,1);
            yield return null; yield return null;
            Assert.AreEqual(UnityEngine.Color.white,pips[0].color);
            yield return new WaitForSeconds(.4f);
            Assert.AreEqual(UnityEngine.Color.white,pips[0].color);
            Assert.AreEqual("Low",pips[0].sprite.name);
            Assert.IsTrue(Run.SuspendToMenu());yield return null;yield return null;
            Assert.IsNull(GameObject.Find("CourtAir"));
            SceneManager.LoadScene("Game");yield return Stable();
            var resumed=GameObject.Find("CourtAir");
            Assert.IsNotNull(resumed);
            Assert.AreEqual("Low",AirBubbles(resumed.transform)[0].sprite.name);
            File.WriteAllText(Path.Combine(AirEvidence,"LatestMotion.txt"),dir);
        }
        finally
        {
            Time.captureFramerate=previous;
            if(had)PlayerPrefs.SetInt(key,motion);else PlayerPrefs.DeleteKey(key);
        }
    }

    [UnityTest] public IEnumerator CourtAirPopsAfterFloodAndRevealsBubblesInOrder()
    {
        yield return AirViewport(720,1280);
        yield return LaunchCourt("reef_spearman","hammerhead_bruiser","pearl_thief");
        yield return Move();
        var state=Run.Board.Aquatic;
        var air=Object.FindFirstObjectByType<PlayerPanelUI>().transform.Find("CourtAir");
        var face=air.Find("Face");
        var label=face.Find("Air").GetComponent<TMP_Text>();
        var water=Object.FindFirstObjectByType<CourtFloodGraphic>();
        string key=PresentationPreferences.ReducedMotionKey;
        bool had=PlayerPrefs.HasKey(key);
        int motion=PlayerPrefs.GetInt(key), previousRate=Time.captureFramerate;
        string dir=Path.GetFullPath(Path.Combine(AirEvidence,"Entrance-"+Guid.NewGuid().ToString("N")));
        Directory.CreateDirectory(dir);
        try
        {
            PlayerPrefs.SetInt(key,0);
            Time.captureFramerate=30;
            state.StartFlood(18,Run.MoveClock.Tick);
            bool[] countsSeen=new bool[AquaticEnvironmentState.AirCapacity+1];
            int lastCount=0;
            float peak=0;
            bool sawSmallPanel=false;
            for(int frame=0;frame<85;frame++)
            {
                yield return null;
                ScreenCapture.CaptureScreenshot(Path.Combine(dir,$"{frame:D3}.png"));
                if(water.FillAmount<1)
                {
                    Assert.IsFalse(air.gameObject.activeSelf,"AIR waits for the rising water");
                    continue;
                }
                Assert.IsTrue(air.gameObject.activeSelf);
                label.ForceMeshUpdate();
                Assert.AreEqual(1,label.textInfo.lineCount,"AIR stays on one line through the bounce");
                var pips=AirBubbles(air);
                int count=pips.TakeWhile(p=>p.rectTransform.localScale.x>0).Count();
                Assert.IsTrue(pips.Skip(count).All(p=>p.rectTransform.localScale.x==0),"no out-of-order bubbles");
                Assert.That(count,Is.GreaterThanOrEqualTo(lastCount));
                countsSeen[count]=true;
                lastCount=count;
                sawSmallPanel |= face.localScale.x<.8f && count==0;
                peak=Mathf.Max(peak,face.localScale.x);
            }
            Assert.IsTrue(sawSmallPanel && peak>1.04f,"the frame grows past its resting size");
            Assert.That(countsSeen,Is.All.True,"every bubble arrives separately");
            Assert.IsTrue(AirSettled(air));
            Assert.AreEqual(AquaticEnvironmentState.AirCapacity,state.air);
            yield return Until(()=>Directory.GetFiles(dir,"*.png").Length==85,"all entrance frames saved");

            state.Drain(1); yield return null; yield return null;
            Assert.IsFalse(air.gameObject.activeSelf);
            state.StartFlood(18,Run.MoveClock.Tick);
            yield return Until(()=>air.gameObject.activeSelf && face.localScale.x<1,"second flood replays entrance");
            var controls=Run.GetComponent<RunControlsUI>();
            controls.OpenSettings(); yield return null;
            Vector3 paused=face.localScale;
            yield return new WaitForSecondsRealtime(.25f);
            Assert.AreEqual(paused,face.localScale);
            controls.Close();
            PlayerPrefs.SetInt(key,1);
            yield return null; yield return null;
            Assert.IsTrue(AirSettled(air),"Reduced Motion settles an entrance already in progress");
            state.Drain(1); yield return null; yield return null;
            state.StartFlood(18,Run.MoveClock.Tick);
            yield return null; yield return null;
            Assert.IsTrue(AirSettled(air),"Reduced Motion shows every bubble immediately");
            File.WriteAllText(Path.Combine(AirEvidence,"LatestEntrance.txt"),dir);
        }
        finally
        {
            Time.captureFramerate=previousRate;
            if(had)PlayerPrefs.SetInt(key,motion);else PlayerPrefs.DeleteKey(key);
        }
    }
}
