#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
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
            yield return Until(()=>Screen.width==360 && Screen.height==640,"compact Game view");
            yield return LaunchUnified(hudFixture:true);
            yield return Until(()=>Object.FindFirstObjectByType<CrystalResonanceHud>()?.transform.Find("ResonanceTrack/Committed")!=null,"score track constructed");
            var hud=Object.FindFirstObjectByType<CrystalResonanceHud>();
            var crystal=hud.transform.Find("ResonanceStoryCrystal").GetComponent<Image>();
            var track=(RectTransform)hud.transform.Find("ResonanceTrack");
            var fill=(RectTransform)track.Find("Committed");
            var preview=(RectTransform)track.Find("Provisional");
            var state=Run.Resonance.Capture();
            foreach(int charge in new[]{0,11,12,13,39,40,41,69,70,71,95,100})
            {
                state.charge=charge;state.masteryMask=7;state.score=987654;
                state.triggeredMask=(charge>=12?1:0)|(charge>=40?2:0)|(charge>=70?4:0);
                state.claimedMask=(charge>12?1:0)|(charge>40?2:0)|(charge>70?4:0);
                Run.Resonance.Restore(state);
                yield return null;
                float pixel=track.rect.height/7;
                float endpoint=Mathf.Round(track.rect.width*charge/(100f*pixel))*pixel;
                float pendingEnd=Mathf.Round(track.rect.width*Mathf.Min(charge+3,100)/(100f*pixel))*pixel;
                Assert.That(fill.rect.width,Is.EqualTo(endpoint).Within(.01f));
                Assert.That(fill.rect.width+preview.rect.width,Is.EqualTo(pendingEnd).Within(.01f));
                int bit=0;
                foreach(int notch in Run.Resonance.Tuning.milestones)
                {
                    var marker=track.Find("CardNotch"+notch).GetComponent<Image>();
                    var rect=marker.rectTransform;
                    var center=track.InverseTransformPoint(rect.TransformPoint(rect.rect.center));
                    Assert.That(center.x,Is.EqualTo(track.rect.width*notch/Run.Resonance.Tuning.capacity).Within(pixel));
                    Assert.That(center.y,Is.EqualTo(track.rect.center.y).Within(.01f));
                    Assert.That(rect.rect.height,Is.EqualTo(track.rect.height-2*pixel).Within(.01f));
                    Assert.AreEqual((state.claimedMask&(1<<bit))!=0 ? "DiamondClaimed" :
                        (state.triggeredMask&(1<<bit))!=0 ? "DiamondQueued" : "DiamondUpcoming", marker.sprite.name);
                    bit++;
                }
                Assert.IsNull(ZoneTransitionView.Active);
                string screenshot = Environment.GetEnvironmentVariable("DM_SCORE_PLAQUE_SCREENSHOT");
                if (charge == 69 && !string.IsNullOrEmpty(screenshot))
                    ScreenCapture.CaptureScreenshot(screenshot);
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
            Assert.AreEqual(192*hud.CrystalDensity,overlay.texture.width,"Travel uses the HUD drawing at its native density");
            var bounds=GameplayPixelLayoutController.ScreenRect(overlay.rectTransform);
            Assert.That(Vector2.Distance(bounds.center,origin.center),Is.LessThan(1.1f));
            Assert.That(bounds.width*20/48,Is.EqualTo(origin.width).Within(1));
            Assert.That(bounds.height*26/48,Is.EqualTo(origin.height).Within(1));
            Assert.AreEqual(0,Time.timeScale);
            yield return Until(()=>overlay.uvRect.x>0,"fracture advances on unscaled time");
            Assert.IsTrue(view && overlay,"The charging overlay remains live while its first fracture frame is displayed");
            view.gameObject.SendMessage("OnApplicationPause",true);
            var frame=overlay.uvRect;
            yield return new WaitForSecondsRealtime(.18f);
            Assert.AreEqual(frame,overlay.uvRect);
            view.SendMessage("OnApplicationPause",false);
            view.SendMessage("OnApplicationFocus",true);
            view.SendMessage("OnApplicationFocus",false);
            yield return new WaitForSecondsRealtime(.16f);
            Assert.AreEqual(frame,overlay.uvRect);
            view.SendMessage("OnApplicationFocus",true);
            var large = Resources.Load<Texture2D>("UI/DungeonEntry/CrystalCycle");
            var burst = Resources.Load<Texture2D>("UI/DungeonEntry/CrystalBurst");
            Assert.NotNull(large);
            Assert.NotNull(burst);
            yield return Until(()=>overlay.texture==large && overlay.rectTransform.anchoredPosition == Vector2.zero,"loading crystal reaches center at full size");
            Assert.That(GameplayPixelLayoutController.ScreenRect(overlay.rectTransform).width,Is.EqualTo(96).Within(1));
            yield return Until(()=>overlay.texture==burst && view.Cover>0,"smoke accompanies the large crystal burst");
            Assert.That(GameplayPixelLayoutController.ScreenRect(overlay.rectTransform).width,Is.EqualTo(144).Within(1));
            yield return Until(()=>ZoneTransitionView.Active==null,"failed travel releases its source crystal");
            Assert.AreEqual(1,prepared);Assert.IsTrue(crystal.enabled);Assert.AreEqual(100,Run.Resonance.Committed);
        }
        finally {PresentationPreferences.SetReducedMotion(reduced);}
    }

    [UnityTest] public IEnumerator ScoreHudUsesLiveCapacityAndPreservesLongScoreDigits()
    {
        var tuning=CrystalResonanceTuning.Current;
        var thresholds=tuning.milestones;
        int capacity=tuning.capacity;
        var culture=System.Globalization.CultureInfo.CurrentCulture;
        try
        {
            tuning.milestones=new[]{15,48,87};
            tuning.capacity=120;
            yield return LaunchUnified(hudFixture:true);
            var hud=Object.FindFirstObjectByType<CrystalResonanceHud>();
            var track=(RectTransform)hud.transform.Find("ResonanceTrack");
            foreach (int milestone in tuning.milestones)
            {
                var marker=(RectTransform)track.Find("CardNotch"+milestone);
                float actual=track.InverseTransformPoint(marker.TransformPoint(marker.rect.center)).x;
                Assert.That(actual,Is.EqualTo(track.rect.width*milestone/120f).Within(marker.rect.width/5));
            }
            var state=Run.Resonance.Capture();
            state.score=long.MaxValue;
            foreach (string locale in new[]{"en-US","fr-FR"})
            {
                System.Globalization.CultureInfo.CurrentCulture=new System.Globalization.CultureInfo(locale);
                Run.Resonance.Restore(state);
                yield return null;
                var text=hud.GetComponentInChildren<TMP_Text>();
                text.ForceMeshUpdate();
                Assert.That(text.GetParsedText(),Does.Contain(long.MaxValue.ToString("N0")));
                Assert.That(text.textBounds.max.x,Is.LessThanOrEqualTo(text.rectTransform.rect.xMax+.5f));
            }
        }
        finally
        {
            tuning.capacity=capacity;
            tuning.milestones=thresholds;
            System.Globalization.CultureInfo.CurrentCulture=culture;
        }
    }

    [UnityTest] public IEnumerator BankedResonanceTravelsThroughIntermediatePixels()
    {
        bool reduced=PresentationPreferences.ReducedMotion;
        int oldRate=Time.captureFramerate;
        try
        {
            PresentationPreferences.SetReducedMotion(false);
            yield return LaunchUnified(hudFixture:true);
            var meter=Run.Resonance;
            var state=meter.Capture();
            state.charge=22;
            state.triggeredMask=state.claimedMask=1;
            meter.Restore(state);
            var hud=Object.FindFirstObjectByType<CrystalResonanceHud>();
            var track=(RectTransform)hud.transform.Find("ResonanceTrack");
            var fill=(RectTransform)track.Find("Committed");
            float pixel=track.rect.height/7;
            float Endpoint(int charge)=>Mathf.Round(track.rect.width*charge/(meter.Tuning.capacity*pixel))*pixel;
            float start=Endpoint(22);
            Assert.That(fill.rect.width,Is.EqualTo(start).Within(.01f),"Continue shows the saved fill immediately");
            Time.captureFramerate=30;
            string folder=Environment.GetEnvironmentVariable("DM_SCORE_FILL_FRAMES");
            if (!string.IsNullOrEmpty(folder)) Directory.CreateDirectory(folder);
            KillEncounter();
            yield return Until(()=>meter.Committed>22,"encounter reward banked");
            float end=Endpoint(meter.Committed), previous=start;
            bool intermediate=false;
            // The HUD uses unscaled seconds. A batch editor can render 45
            // frames in far less than the 1.5 seconds represented by the recording.
            double deadline=Time.realtimeSinceStartupAsDouble+1.5;
            for(int frame=0;Time.realtimeSinceStartupAsDouble<deadline;frame++)
            {
                float width=fill.rect.width;
                intermediate |= width>start && width<end;
                Assert.That(width,Is.InRange(previous,end+.01f),"Fill advances without overshoot");
                Assert.That(width/pixel,Is.EqualTo(Mathf.Round(width/pixel)).Within(.001f));
                previous=width;
                if (frame<45 && !string.IsNullOrEmpty(folder))
                    ScreenCapture.CaptureScreenshot(Path.Combine(folder,$"bank-{frame:D2}.png"));
                yield return null;
            }
            Assert.IsTrue(intermediate,"Banked charge must visibly advance before reaching its target");
            Assert.That(fill.rect.width,Is.EqualTo(end).Within(.01f));
        }
        finally { Time.captureFramerate=oldRate;PresentationPreferences.SetReducedMotion(reduced); }
    }

    // Optional recording of an ordinary run. The existing input driver plays the
    // production board, accepts offers and earns the trip through settlement.
    [UnityTest] public IEnumerator RecordEarnedScoreCrystalTravel()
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
            yield return LaunchUnified(hudFixture:true);
            var driver=new HumanLikePlaytestDriver(ResonancePlaystyle.Skilled,19207);
            float start=Time.realtimeSinceStartup,last=-1,arrived=-1;
            var controls=Run.GetComponent<RunControlsUI>();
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
                // A desktop focus change opens the real Settings panel. Resume
                // through its own button so the recorded run can continue legally.
                if (controls && controls.IsModalOpen && Time.timeScale == 0)
                {
                    var resume=controls.GameplayCanvas.GetComponentsInChildren<Button>(false)
                        .FirstOrDefault(button=>button.name=="Resume" && button.interactable);
                    if (resume) resume.onClick.Invoke();
                }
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
