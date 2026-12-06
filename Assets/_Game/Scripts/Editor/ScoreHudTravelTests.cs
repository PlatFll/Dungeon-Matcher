#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public sealed partial class ForestFoundationPlayTests
{
    private static void AssertScoreOnly(CrystalResonanceHud hud)
    {
        var labels = hud.GetComponentsInChildren<TMP_Text>(true);
        Assert.That(labels, Has.Length.EqualTo(1), "The score is the plaque's only text");
        labels[0].ForceMeshUpdate();
        var inkBottom = labels[0].rectTransform.TransformPoint(labels[0].textBounds.min);
        var plaque = (RectTransform)hud.transform;
        Assert.That(plaque.InverseTransformPoint(inkBottom).y, Is.GreaterThanOrEqualTo(plaque.rect.yMin));
    }

    [UnityTest] public IEnumerator ScoreCrystalRespectsSealsAndHandsOffAtItsVisiblePosition()
    {
        bool reduced=PresentationPreferences.ReducedMotion;
        try
        {
            PresentationPreferences.SetReducedMotion(false);
            GameplayPixelLayoutTests.SetGameViewSize(new Vector2Int(360,640));
            yield return LaunchUnified();
            yield return Until(()=>Object.FindFirstObjectByType<CrystalResonanceHud>()?.transform.Find("ResonanceTrack/Committed")!=null,"score track constructed");
            var hud=Object.FindFirstObjectByType<CrystalResonanceHud>();
            var crystal=hud.transform.Find("ResonanceStoryCrystal").GetComponent<Image>();
            var track=(RectTransform)hud.transform.Find("ResonanceTrack");
            var fill=(RectTransform)track.Find("Committed");
            var preview=(RectTransform)track.Find("Provisional");
            var state=Run.Resonance.Capture();
            foreach(int charge in new[]{0,25,50,75,95,100})
            {
                state.charge=charge;state.masteryMask=7;state.score=987654;
                Run.Resonance.Restore(state);
                yield return null;
                float pixel=crystal.rectTransform.rect.width/crystal.sprite.rect.width;
                float endpoint=Mathf.Round(track.rect.width*charge/(100f*pixel))*pixel;
                float pendingEnd=Mathf.Round(track.rect.width*Mathf.Min(charge+3,100)/(100f*pixel))*pixel;
                Assert.That(fill.rect.width,Is.EqualTo(endpoint).Within(.01f));
                Assert.That(fill.rect.width+preview.rect.width,Is.EqualTo(pendingEnd).Within(.01f));
                foreach(int notch in Run.Resonance.Tuning.milestones)
                    Assert.That(((RectTransform)track.Find("CardNotch"+notch)).anchoredPosition.x/track.rect.width,
                        Is.EqualTo(notch/100f).Within(.009f));
                Assert.IsNull(ZoneTransitionView.Active);
            }
            Assert.IsTrue(Run.Resonance.Sealed);
            AssertScoreOnly(hud);
            var origin=GameplayPixelLayoutController.ScreenRect(crystal.rectTransform);
            int prepared=0;
            var view=ZoneTransitionView.Create(Run);
            Assert.IsTrue(view.TryPlay("Travel fixture",()=>{prepared++;return false;}));
            Assert.IsFalse(view.TryPlay("Duplicate"));
            Assert.IsFalse(crystal.enabled);
            var overlay=view.transform.Find("TravelCrystal").GetComponent<RawImage>();
            var bounds=GameplayPixelLayoutController.ScreenRect(overlay.rectTransform);
            Assert.That(Vector2.Distance(bounds.center,origin.center),Is.LessThan(1.1f));
            Assert.That(bounds.width*20/48,Is.EqualTo(origin.width).Within(1));
            Assert.That(bounds.height*26/48,Is.EqualTo(origin.height).Within(1));
            Assert.AreEqual(0,Time.timeScale);
            yield return Until(()=>overlay.uvRect.x>0,"fracture advances on unscaled time");
            view.SendMessage("OnApplicationPause",true);
            var frame=overlay.uvRect;
            yield return new WaitForSecondsRealtime(.18f);
            Assert.AreEqual(frame,overlay.uvRect);
            view.SendMessage("OnApplicationPause",false);
            view.SendMessage("OnApplicationFocus",true);
            view.SendMessage("OnApplicationFocus",false);
            yield return new WaitForSecondsRealtime(.16f);
            Assert.AreEqual(frame,overlay.uvRect);
            view.SendMessage("OnApplicationFocus",true);
            yield return Until(()=>ZoneTransitionView.Active==null,"failed travel releases its source crystal");
            Assert.AreEqual(1,prepared);Assert.IsTrue(crystal.enabled);Assert.AreEqual(100,Run.Resonance.Committed);
        }
        finally {PresentationPreferences.SetReducedMotion(reduced);}
    }

    // Optional recording of an ordinary run. The existing input driver plays the
    // production board, accepts offers and earns the trip through settlement.
    [UnityTest, Timeout(750000)] public IEnumerator RecordEarnedScoreCrystalTravel()
    {
        string folder=Environment.GetEnvironmentVariable("DM_SCORE_CAPTURE");
        if(string.IsNullOrEmpty(folder)) Assert.Ignore("Set DM_SCORE_CAPTURE to record a full visit.");
        Directory.CreateDirectory(folder);
        bool reduced=PresentationPreferences.ReducedMotion;
        try
        {
            PresentationPreferences.SetReducedMotion(false);
            profile.Dispose();
            var save=new AccountSave{potions=3,bombs=3,equipPotions=true,equipBombs=true};
            save.characters.Add(new CharacterProgress{id="skeleton",level=15});
            File.WriteAllText(path,JsonUtility.ToJson(save));
            profile=AccountProgression.UseDisposableProfile(path);
            GameplayPixelLayoutTests.SetGameViewSize(new Vector2Int(720,1280));
            yield return LaunchUnified();
            var driver=new HumanLikePlaytestDriver(ResonancePlaystyle.Skilled,19207);
            float start=Time.realtimeSinceStartup,last=-1,arrived=-1;
            int count=0,visit=Run.Travel.State.visit;
            bool burst=false,covered=false;
            long departureScore=0;
            using var rows=new StreamWriter(Path.Combine(folder,"samples.csv"));
            rows.WriteLine("ms,charge,pending,score,visit,wave,phase,swaps,cards,zone");
            while(arrived<0 || Time.realtimeSinceStartup-arrived<.6f)
            {
                float now=Time.realtimeSinceStartup-start;
                Assert.Less(now,720,"No earned zone travel within the recording window");
                var run=Run;
                var view=ZoneTransitionView.Active;
                string phase=view ? view.Phase : "Board";
                if(run && run.Resonance?.Enabled==true)
                {
                    Assert.IsFalse(run.IsFinished,"The recorded player was defeated before travel");
                    if(phase=="Charging"){burst=true;departureScore=run.Resonance.RunScore;}
                    covered|=phase=="Covered";
                    if(run.Travel.State.visit!=visit && run.Travel.State.stage==0 && !view && arrived<0)
                    {
                        arrived=Time.realtimeSinceStartup;
                        Assert.AreEqual(0,run.Resonance.Committed);
                        Assert.AreEqual(departureScore,run.Resonance.RunScore);
                    }
                    if(now-last>=(view || run.Resonance.Committed>=90 ? 1/30f : .1f))
                    {
                        last=now;int ms=Mathf.RoundToInt(now*1000);
                        ScreenCapture.CaptureScreenshot(Path.Combine(folder,$"{count++:00000}-{ms:000000}.png"));
                        rows.WriteLine($"{ms},{run.Resonance.Committed},{run.Resonance.Pending},{run.Resonance.RunScore},{run.Travel.State.visit},{run.Waves.CurrentWave},{phase},{driver.Swaps},{driver.CardPicks},{run.Zone.Definition.zoneId}");
                        if(count%40==0) rows.Flush();
                    }
                    if(!view && arrived<0 && run.Continuation.CanCapture && !run.Continuation.IsRestoring)
                        driver.Step(run);
                }
                yield return null;
            }
            Assert.IsTrue(burst && covered);Assert.Greater(driver.Swaps,0);Assert.GreaterOrEqual(driver.CardPicks,3);
        }
        finally {PresentationPreferences.SetReducedMotion(reduced);}
    }
}
#endif
