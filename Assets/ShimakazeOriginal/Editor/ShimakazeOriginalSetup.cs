using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
public static class ShimakazeOriginalSetup {
 const string Folder="Assets/ShimakazeOriginal";
 const string Model=Folder+"/shimakaze_core_v2.fbx";

 static Vector3[] ReadDirections(GameObject obj){
  var ts=obj.GetComponentsInChildren<Transform>(true);
  Func<string,Transform> bone=n=>ts.First(t=>t.name==n);
  string[,] pairs={{"root","neck"},{"arm_l","forearm_l"},{"forearm_l","wrist_l"},{"arm_r","forearm_r"},{"forearm_r","wrist_r"}};
  var result=new Vector3[5];
  // World directions include the FBX root's axis conversion. Do not compare raw root-local Y-up/Z-up coordinates.
  for(int i=0;i<5;i++)result[i]=(bone(pairs[i,1]).position-bone(pairs[i,0]).position).normalized;
  return result;
 }
 static void ValidatePose(Avatar targetAvatar,AnimationClip humanoid){
  const string rawPath="Assets/ShimakazeDiagnostics/Generic_shimakaze_core_v2.fbx";
  var rawClip=AssetDatabase.LoadAllAssetsAtPath(rawPath).OfType<AnimationClip>().FirstOrDefault(c=>ClipId(c.name)=="FC_CH0010_01_HOME_LOOP_N"&&!c.name.StartsWith("__preview__"));
  if(!rawClip||rawClip.isHumanMotion)throw new Exception("缺少Generic待机对照，请先运行生成姿势诊断报告菜单。角色未修改。");
  var scene=EditorSceneManager.NewPreviewScene();GameObject raw=null,target=null;
  var report=new System.Text.StringBuilder();bool pass=true;
  try{
   raw=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(rawPath));
   target=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/未命名.fbx"));
   UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(raw,scene);UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(target,scene);
   var a=target.GetComponent<Animator>();if(!a)a=target.AddComponent<Animator>();a.avatar=targetAvatar;a.runtimeAnimatorController=null;a.applyRootMotion=false;
   foreach(float time in new[]{0f,3f,6f}){
    AnimationMode.StartAnimationMode();
    try{
     AnimationMode.BeginSampling();AnimationMode.SampleAnimationClip(raw,rawClip,time);AnimationMode.SampleAnimationClip(target,humanoid,time);AnimationMode.EndSampling();
     var rd=ReadDirections(raw);var td=ReadDirections(target);
     report.AppendLine("time="+time+" sourceTilt="+Vector3.Angle(rd[0],Vector3.up)+" targetTilt="+Vector3.Angle(td[0],Vector3.up));
     for(int i=0;i<5;i++){float err=Vector3.Angle(rd[i],td[i]);report.AppendLine("segment "+i+" angularError="+err);if(err>(i==0?8f:20f))pass=false;}
    }finally{AnimationMode.StopAnimationMode();}
   }
  }finally{
   if(raw)UnityEngine.Object.DestroyImmediate(raw);if(target)UnityEngine.Object.DestroyImmediate(target);EditorSceneManager.ClosePreviewScene(scene);
   System.IO.File.WriteAllText("ShimakazeV3Validation.txt",report.ToString());
  }
  if(!pass)throw new Exception("姿势对照未通过，已阻止接入，角色未修改。报告已保存到项目根目录 ShimakazeV3Validation.txt；告诉我报告好了即可。");
 }
 static string ClipId(string name){
  int start=name.IndexOf("FC_CH0010_01_",StringComparison.Ordinal);
  if(start<0)return name;
  name=name.Substring(start);
  const string suffix="_Shimakaze_Armature";
  if(name.EndsWith(suffix,StringComparison.Ordinal))name=name.Substring(0,name.Length-suffix.Length);
  return name;
 }
 [MenuItem("Tools/Shimakaze/V3 验证后接入（先检查姿势）")]
 public static void Install(){
  if(EditorApplication.isPlaying||AnimationMode.InAnimationMode()){Debug.LogError("请先退出播放模式。");return;}
  var go=Selection.activeGameObject;
  var animator=go?go.GetComponentInChildren<Animator>(true):null;
  if(!animator||!animator.gameObject.scene.IsValid()){EditorUtility.DisplayDialog("岛风动作","请在Hierarchy选中当前岛风角色（包含Animator的对象或其父对象）。","确定");return;}
  if(!animator.avatar||!animator.avatar.isHuman||!animator.runtimeAnimatorController){Debug.LogError("当前角色需要有效Humanoid Avatar和现有Animator Controller。");return;}
  var reference=AssetImporter.GetAtPath("Assets/未命名.fbx") as ModelImporter;
  var importer=AssetImporter.GetAtPath(Model) as ModelImporter;
  if(reference==null||importer==null){Debug.LogError("缺少原角色FBX或新动作FBX，请等待导入完成。");return;}
  try {
   EditorUtility.DisplayProgressBar("岛风原版动作","配置骨骼映射及动画导入…",.2f);
   // Recover from a failed Humanoid import before reading the source hierarchy.
   importer.animationType=ModelImporterAnimationType.Generic;
   importer.avatarSetup=ModelImporterAvatarSetup.CreateFromThisModel;
   importer.sourceAvatar=null;
   importer.SaveAndReimport();
   var hd=importer.humanDescription;
   hd.human=reference.humanDescription.human;
   var model=AssetDatabase.LoadAssetAtPath<GameObject>(Model);
   var knownRest=reference.humanDescription.skeleton.ToDictionary(b=>b.name,b=>b);
   if(!model)throw new Exception("Generic重新导入失败；未修改角色。");
   hd.skeleton=model.GetComponentsInChildren<Transform>(true).Select(t=>{
    SkeletonBone referenceBone;
    bool matched=knownRest.TryGetValue(t.name,out referenceBone);
    // Construct a fresh struct: copying SkeletonBone also copies its hidden parentName.
    return new SkeletonBone{name=t.name,position=matched?referenceBone.position:t.localPosition,rotation=matched?referenceBone.rotation:t.localRotation,scale=matched?referenceBone.scale:t.localScale};
   }).ToArray();
   hd.armStretch=.05f;hd.legStretch=.05f;hd.upperArmTwist=.5f;hd.lowerArmTwist=.5f;hd.upperLegTwist=.5f;hd.lowerLegTwist=.5f;hd.feetSpacing=0;
   importer.animationType=ModelImporterAnimationType.Human;
   importer.avatarSetup=ModelImporterAvatarSetup.CreateFromThisModel;
   importer.humanDescription=hd;importer.importAnimation=true;
   importer.animationCompression=ModelImporterAnimationCompression.Off;
   var settings=importer.defaultClipAnimations.Where(c=>c.lastFrame>c.firstFrame).ToArray();
   foreach(var c in settings){c.loopTime=ClipId(c.name).Contains("HOME_LOOP")||ClipId(c.name)=="FC_CH0010_01_MOVE_N"||ClipId(c.name)=="FC_CH0010_01_MOVE_HN";c.lockRootRotation=true;c.lockRootHeightY=true;c.lockRootPositionXZ=true;}
   importer.clipAnimations=settings;importer.SaveAndReimport();
   var sourceAvatar=AssetDatabase.LoadAllAssetsAtPath(Model).OfType<Avatar>().FirstOrDefault();
   if(!sourceAvatar||!sourceAvatar.isValid||!sourceAvatar.isHuman)throw new Exception("源Avatar创建失败；没有修改角色。请查看Console中avatar creation failed的具体原因。");
   var clips=AssetDatabase.LoadAllAssetsAtPath(Model).OfType<AnimationClip>().Where(c=>!c.name.StartsWith("__preview__")).ToArray();
   Func<string,AnimationClip> find=n=>clips.SingleOrDefault(c=>ClipId(c.name)==n);
   var idle=find("FC_CH0010_01_HOME_LOOP_N");var move=find("FC_CH0010_01_MOVE_N");var fast=find("FC_CH0010_01_MOVE_HN");
   if(idle==null||move==null||fast==null)throw new Exception("未找到必要片段。idle="+(idle!=null)+", move="+(move!=null)+", fast="+(fast!=null)+"；已导入："+string.Join(", ",clips.Select(c=>c.name)));
   if(!idle.isHumanMotion||!move.isHumanMotion||!fast.isHumanMotion)throw new Exception("已找到片段，但Humanoid标记无效：idle="+idle.isHumanMotion+", move="+move.isHumanMotion+", fast="+fast.isHumanMotion+"。请查看动作FBX的Rig/Configure。角色未修改。");
   ValidatePose(animator.avatar,idle);
   var current=animator.runtimeAnimatorController;
   var controller=new AnimatorOverrideController(current);
   var pairs=new List<KeyValuePair<AnimationClip,AnimationClip>>();controller.GetOverrides(pairs);int changed=0;
   for(int i=0;i<pairs.Count;i++){
    string n=pairs[i].Key.name;AnimationClip replacement=null;
    var sourcePath=AssetDatabase.GetAssetPath(pairs[i].Key);
    if(sourcePath.EndsWith(".fbx",StringComparison.OrdinalIgnoreCase))n=System.IO.Path.GetFileNameWithoutExtension(sourcePath).Replace(".anim","");
    if(n=="Stand--Idle")replacement=idle;
    else if(n=="Locomotion--Walk_N")replacement=move;
    else if(n=="Locomotion--Run_N"||n=="Locomotion--Run_S")replacement=fast;
    if(replacement){pairs[i]=new KeyValuePair<AnimationClip,AnimationClip>(pairs[i].Key,replacement);changed++;}
   }
   if(changed==0){UnityEngine.Object.DestroyImmediate(controller);throw new Exception("现有控制器中的动画名称与Starter Assets不同，没有修改角色。");}
   controller.ApplyOverrides(pairs);
   string asset=AssetDatabase.GenerateUniqueAssetPath(Folder+"/ShimakazeOriginal.overrideController");AssetDatabase.CreateAsset(controller,asset);
   Undo.RecordObject(animator,"Apply Shimakaze original animations");animator.runtimeAnimatorController=controller;animator.applyRootMotion=false;
   PrefabUtility.RecordPrefabInstancePropertyModifications(animator);EditorSceneManager.MarkSceneDirty(animator.gameObject.scene);AssetDatabase.SaveAssets();
   Debug.Log("岛风原版动作已接入："+changed+" 个待机/移动引用。保留原跳跃和控制逻辑；海上移动不是陆地跑步。场景尚未保存，可Ctrl+Z撤销。",animator);
   EditorUtility.DisplayDialog("接入完成","已替换待机、步行、跑步动画引用。点击Play验证；确认满意后保存场景。原控制器未覆盖，Ctrl+Z可撤销本次角色修改。","确定");
  }catch(Exception e){Debug.LogException(e);EditorUtility.DisplayDialog("接入未完成",e.Message,"确定");}
  finally{EditorUtility.ClearProgressBar();}
 }
}
