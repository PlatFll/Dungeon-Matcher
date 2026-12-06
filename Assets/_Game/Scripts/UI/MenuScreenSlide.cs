using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Moves the live menu page and blocks the exposed controls until it lands.</summary>
public sealed class MenuScreenSlide : MonoBehaviour
{
    private static MenuScreenSlide moving;
    private RectTransform page;
    private float offset;
    public static float ScreenOffset(Transform content) =>
        moving && (content == moving.page || content.IsChildOf(moving.page)) ? moving.offset : 0;

    public static void Play(RectTransform page, bool entering, Action finished=null)
    {
        var effect=page.GetComponent<MenuScreenSlide>();
        if (!effect) effect=page.gameObject.AddComponent<MenuScreenSlide>();
        effect.Begin(entering,finished);
    }

    private RectTransform blocker;
    private Vector2 resting;
    private Canvas canvas;
    private float unitsPerPixel;
    private bool globalRoot;
    private bool running;
    private void Begin(bool entering,Action finished)
    {
        page=(RectTransform)transform;
        canvas=GetComponentInParent<Canvas>().rootCanvas;
        var parent=(RectTransform)page.parent;
        var camera=canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(parent,Vector2.zero,camera,out var origin);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(parent,Vector2.up*100,camera,out var sample);
        unitsPerPixel=(sample.y-origin.y)/100;
        globalRoot=TryGetComponent<GlobalMenuPixelRoot>(out _);
        float height=UnityEngine.Device.Screen.height;
        float from=running?offset:entering?height:0;
        if(running) StopAllCoroutines();
        else resting=page.anchoredPosition;
        if(!blocker)
        {
            blocker=GameUi.Rect("NavigationInputShield",canvas.transform,Vector2.zero,Vector2.zero);
            blocker.anchorMin=Vector2.zero;blocker.anchorMax=Vector2.one;
            blocker.offsetMin=blocker.offsetMax=Vector2.zero;
            blocker.gameObject.AddComponent<Image>().color=Color.clear;
        }
        moving=this;running=true;
        StartCoroutine(Slide(from,entering?0:height,finished));
    }
    private IEnumerator Slide(float from,float to,Action finished)
    {
        float duration=PresentationPreferences.ReducedMotion?0:.28f;
        for(float t=0;t<duration;t+=Time.unscaledDeltaTime)
        {
            offset=Mathf.Round(Mathf.SmoothStep(from,to,t/duration));
            if(!globalRoot) page.anchoredPosition=resting+Vector2.up*(offset*unitsPerPixel);
            yield return null;
        }
        ResetSlide();
        finished?.Invoke();
    }
    private void ResetSlide()
    {
        if(!running)return;
        running=false;offset=0;
        if(moving==this)moving=null;
        if(!globalRoot && page)page.anchoredPosition=resting;
        if(blocker){blocker.gameObject.SetActive(false);Destroy(blocker.gameObject);}
    }
    private void OnDisable()=>ResetSlide();
}
