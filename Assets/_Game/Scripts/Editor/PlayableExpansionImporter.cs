using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.UI;

public static class PlayableExpansionImporter
{
    private const string Art="Assets/_Game/Art/PlayableExpansion/";
    private const string Clips="Assets/_Game/Animations/PlayableExpansion/";
    private const string Abilities="Assets/_Game/Data/Player Abilities/";
    private const string Players="Assets/_Game/Resources/Players/";
    [Serializable] private class Timing { public int[] durations_ms; }
    [MenuItem("Dungeon Matcher/Art/Import approved playable expansion")]
    public static void Run()
    {
        Directory.CreateDirectory(Clips);
        AssetDatabase.Refresh();
        Import("werewolf","grandma_werewolf","Grandma Werewolf","What Big Teeth You Have!","BITE","Bite one foe. Finish wounded foes to build Appetite. Every third execution empowers the next bite.",ExpansionKit.Werewolf,90,32,GemType.Ruby);
        Import("marionette","haunted_marionette","Haunted Marionette","Pull the Strings","YANK","Yank one foe, then redirect its actions for two moves. Further casts stack up to six moves.",ExpansionKit.Marionette,80,17,GemType.Amethyst);
        Import("doll","music_box_doll","Music Box Doll","Clockwork Waltz","WALTZ","Match the gem in the music box. Each note pulses. Close an act to release three attacks against all foes.",ExpansionKit.MusicBox,80,12,GemType.Sapphire);
        Import("cthulhu","cthulhu","Cthulhu","Tentacle Portals","PORTAL","Choose a gem to cast from two edges. Crossings, cascades and detonations from this cast feed Rift Hunger. Every three unleash a slam.",ExpansionKit.Portal,90,24,GemType.Emerald);
        Sprites("Rift", 1, "Assets/_Game/Resources/PlayableExpansion/");
        Sprites("Tentacle", 1, "Assets/_Game/Resources/PlayableExpansion/");
        ImportDollPortrait();
        ImportPerformance();
        AssetDatabase.SaveAssets();
    }

    public static void ImportPortraits()
    {
        AssetDatabase.Refresh();
        foreach (string phase in new[] { "idle", "action" })
        {
            string key = "werewolf-" + phase;
            Sprites(key, Durations(key).Length);
        }
        ImportDollPortrait();
        AssetDatabase.SaveAssets();
    }

    private static void ImportDollPortrait()
    {
        int[] timing = Durations("doll-idle");
        var frames = Sprites("doll-menu-idle", timing.Length);
        var clip = BuildClip("doll-menu-idle", frames, timing, true);
        string path = Clips + "doll-menu.controller";
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path) ??
            AnimatorController.CreateAnimatorControllerAtPath(path);
        var machine = controller.layers[0].stateMachine;
        var idle = machine.defaultState ?? machine.AddState("Idle");
        idle.motion = clip;
        machine.defaultState = idle;
        var doll = new SerializedObject(AssetDatabase.LoadAssetAtPath<PlayerDefinition>(Players + "Player_doll.asset"));
        doll.FindProperty("menuPortrait").objectReferenceValue = frames[0];
        doll.FindProperty("menuIdleController").objectReferenceValue = controller;
        doll.ApplyModifiedPropertiesWithoutUndo();
    }

    private static int[] Durations(string key) =>
        JsonUtility.FromJson<Timing>(File.ReadAllText("ArtSource/PlayableExpansion/Motion/" + key + ".json")).durations_ms;

    public static void ImportPerformance()
    {
        AssetDatabase.Refresh();
        Sprites("FormationSlam", 10, "Assets/_Game/Resources/PlayableExpansion/", 5);
        var poses = Sprites("doll-poses",3);
        var passing=Sprites("doll-passing",20,Art,5);
        var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(Clips+"doll.controller");
        var machine=controller.layers[0].stateMachine;
        var opening=AssetDatabase.LoadAllAssetsAtPath(Art+"doll-action.png").OfType<Sprite>()
            .OrderBy(s=>s.name,StringComparer.Ordinal).Take(7).ToArray();
        var idle=AssetDatabase.LoadAssetAtPath<PlayerDefinition>(Players+"Player_doll.asset").BattleCharacterSprite;
        opening[0]=idle;
        opening[6]=poses[0];
        SetMove("EnterNote1",opening);
        void Between(string state,int row,Sprite from,Sprite to)
        {
            var cels=new[]{from}.Concat(passing.Skip(5*row).Take(5)).Append(to).ToArray();
            SetMove(state,cels);
        }
        Between("Note2",0,poses[0],poses[1]);
        Between("Note3",1,poses[1],poses[2]);
        Between("Note1",2,poses[2],poses[0]);
        Between("Recover",3,poses[2],idle);
        void SetMove(string name,Sprite[] cels)
        {
            var state = machine.states.Select(s=>s.state).FirstOrDefault(s=>s.name==name) ?? machine.AddState(name);
            foreach (var transition in state.transitions.ToArray()) state.RemoveTransition(transition);
            state.motion=BuildClip("doll-"+name,cels,new[]{35,45,55,55,50,60,10},false);
        }
        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
    }
    private static void Import(string art,string id,string title,string name,string label,string text,ExpansionKit kit,int cost,int damage,GemType affinity)
    {
        var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(Clips+art+".controller") ??
            AnimatorController.CreateAnimatorControllerAtPath(Clips+art+".controller");
        var machine=controller.layers[0].stateMachine;
        if(!controller.parameters.Any(p=>p.name=="Ability")) controller.AddParameter("Ability",AnimatorControllerParameterType.Trigger);
        AnimatorState idle=null, action=null;
        Sprite still=null;
        foreach(var phase in new[]{"idle","action"})
        {
            string clipName=art+"-"+phase;
            int[] durations=Durations(clipName);
            var frames=Sprites(clipName,durations.Length);
            var clip=BuildClip(clipName,frames,durations,phase=="idle");
            var stateName=phase=="idle"?"Idle":"Ability";
            var state=machine.states.Select(s=>s.state).FirstOrDefault(s=>s.name==stateName)??machine.AddState(stateName);
            state.motion=clip;
            foreach(var transition in state.transitions.ToArray()) state.RemoveTransition(transition);
            if (phase == "idle")
            {
                idle = state;
                still = frames[0];
                machine.defaultState = idle;
            }
            else
            {
                action = state;
            }
        }
        var begin=idle.AddTransition(action); begin.hasExitTime=false; begin.duration=0; begin.AddCondition(AnimatorConditionMode.If,0,"Ability");
        var end=action.AddTransition(idle); end.hasExitTime=true; end.exitTime=1; end.duration=0;
        EditorUtility.SetDirty(controller);
        var ability=Asset<ExpansionAbilityDefinition>(Abilities+art+".asset");
        var a=new SerializedObject(ability);
        a.FindProperty("kit").enumValueIndex=(int)kit; a.FindProperty("energyCost").intValue=cost;
        a.FindProperty("baseDamage").intValue=damage;
        a.FindProperty("abilityId").stringValue=id;a.FindProperty("displayName").stringValue=name;
        a.FindProperty("description").stringValue=text;a.FindProperty("buttonLabel").stringValue=label;
        a.FindProperty("meterDisplay").enumValueIndex=1;
        var glyph=Sprites(art+"-color",1)[0];
        a.FindProperty("icon").objectReferenceValue=glyph;a.FindProperty("readyStoneEngraving").objectReferenceValue=glyph;
        a.FindProperty("stoneEngraving").objectReferenceValue=Sprites(art+"-silver",1)[0];
        a.ApplyModifiedPropertiesWithoutUndo();
        var actor=Asset<PlayerDefinition>(Players+"Player_"+art+".asset");var p=new SerializedObject(actor);
        p.FindProperty("playerId").stringValue=id;p.FindProperty("displayName").stringValue=title;
        p.FindProperty("description").stringValue=text;p.FindProperty("battleAnimatorController").objectReferenceValue=controller;
        p.FindProperty("battleCharacterSprite").objectReferenceValue=still;p.FindProperty("menuPortrait").objectReferenceValue=still;
        p.FindProperty("battleReferenceCanvas").vector2Value=new Vector2(64,64);
        p.FindProperty("affinityGemType").enumValueIndex=(int)affinity;p.FindProperty("activeAbility").objectReferenceValue=ability;
        p.ApplyModifiedPropertiesWithoutUndo();
    }
    private static T Asset<T>(string path) where T:ScriptableObject
    {
        var a=AssetDatabase.LoadAssetAtPath<T>(path);
        if(a==null){a=ScriptableObject.CreateInstance<T>();AssetDatabase.CreateAsset(a,path);}return a;
    }
    private static Sprite[] Sprites(string key,int count,string root=Art,int columns=0)
    {
        string path=root+key+".png";
        var importer=(TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType=TextureImporterType.Sprite; importer.spriteImportMode=count==1?SpriteImportMode.Single:SpriteImportMode.Multiple;
        if(columns==0) columns=count;
        importer.GetSourceTextureWidthAndHeight(out int width,out int height);
        int w=width/columns, h=height/(count/columns);
        importer.filterMode=FilterMode.Point; importer.mipmapEnabled=false;importer.spritePixelsPerUnit=64;
        importer.textureCompression=TextureImporterCompression.Uncompressed;importer.npotScale=TextureImporterNPOTScale.None;
        var settings=new TextureImporterSettings();importer.ReadTextureSettings(settings);settings.spriteMeshType=SpriteMeshType.FullRect;importer.SetTextureSettings(settings);
#pragma warning disable CS0618
        if(count>1) importer.spritesheet=Enumerable.Range(0,count).Select(i=>new SpriteMetaData{
            name=key+"_"+i.ToString("00"),rect=new Rect(w*(i%columns),height-h*(1+i/columns),w,h),alignment=(int)SpriteAlignment.Custom,pivot=new Vector2(.5f,4f/h)
        }).ToArray();
#pragma warning restore CS0618
        importer.SaveAndReimport();
        var result=AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().OrderBy(s=>s.name,StringComparer.Ordinal).ToArray();
        if(result.Length!=count)throw new InvalidDataException(key+" has "+result.Length+" of "+count+" frames");
        return result;
    }
    private static AnimationClip BuildClip(string name,Sprite[] frames,int[] ms,bool loop)
    {
        string path=Clips+name+".anim";var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if(clip==null){clip=new AnimationClip();AssetDatabase.CreateAsset(clip,path);}
        clip.ClearCurves();clip.frameRate=200;
        var keys=new ObjectReferenceKeyframe[frames.Length+1];int t=0;
        for(int i=0;i<frames.Length;i++){keys[i]=new ObjectReferenceKeyframe{time=t/1000f,value=frames[i]};t+=ms[i];}
        keys[frames.Length]=new ObjectReferenceKeyframe{time=(t-5)/1000f,value=frames[frames.Length-1]};
        AnimationUtility.SetObjectReferenceCurve(clip,EditorCurveBinding.PPtrCurve("",typeof(Image),"m_Sprite"),keys);
        var settings=AnimationUtility.GetAnimationClipSettings(clip);settings.loopTime=loop;settings.stopTime=t/1000f;
        AnimationUtility.SetAnimationClipSettings(clip,settings);EditorUtility.SetDirty(clip);return clip;
    }
}
