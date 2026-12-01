using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
public static class ShimakazePoseDiagnostics {
 const string Dir="Assets/ShimakazeDiagnostics";
 static readonly string[] Bones={"root","lowerbody_jo","upperbody_jo","waist","chest","neck","head","shoulder_l_jo","arm_l","forearm_l","wrist_l","arm_r","forearm_r","wrist_r"};
 static AnimationClip Idle(string p){return AssetDatabase.LoadAllAssetsAtPath(p).OfType<AnimationClip>().FirstOrDefault(a=>a.name.Contains("FC_CH0010_01_HOME_LOOP_N")&&!a.name.StartsWith("__preview__"));}
 static void Record(StringBuilder text,GameObject obj,string label){
  text.AppendLine("\n--- "+label+" ---");
  var ts=obj.GetComponentsInChildren<Transform>(true);
  foreach(var name in Bones){var t=ts.FirstOrDefault(x=>x.name==name);if(t)text.AppendLine(name+" localQ="+t.localRotation.ToString("F6")+" worldP="+obj.transform.InverseTransformPoint(t.position).ToString("F6"));}
  var hip=ts.FirstOrDefault(t=>t.name=="root");var neck=ts.FirstOrDefault(t=>t.name=="neck");
  if(hip&&neck){var direction=obj.transform.InverseTransformDirection(neck.position-hip.position).normalized;text.AppendLine("HIP_TO_NECK="+direction.ToString("F6")+" tiltFromUp="+Vector3.Angle(direction,Vector3.up).ToString("F3"));}
 }
 static void Sample(StringBuilder log,string path,AnimationClip clip,string label,Scene scene,Avatar avatar=null){
  var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path);if(!prefab)throw new Exception("Missing model "+path);
  var obj=UnityEngine.Object.Instantiate(prefab);SceneManager.MoveGameObjectToScene(obj,scene);
  try{
   var animator=obj.GetComponent<Animator>();if(!animator)animator=obj.AddComponent<Animator>();
   animator.runtimeAnimatorController=null;animator.applyRootMotion=false;if(avatar)animator.avatar=avatar;
   log.AppendLine(label+" avatar="+(animator.avatar?animator.avatar.name:"none")+" clip="+clip.name+" human="+clip.isHumanMotion+" length="+clip.length);
   Record(log,obj,label+" REST");
   foreach(float t in new[]{0f,Mathf.Min(3f,clip.length*.5f)}){
    AnimationMode.StartAnimationMode();
    try{AnimationMode.BeginSampling();AnimationMode.SampleAnimationClip(obj,clip,t);AnimationMode.EndSampling();Record(log,obj,label+" TIME="+t);}
    finally{AnimationMode.StopAnimationMode();}
   }
  }finally{UnityEngine.Object.DestroyImmediate(obj);}
 }
 [MenuItem("Tools/Shimakaze/生成姿势诊断报告（不改角色）")]
 public static void Run(){
  if(EditorApplication.isPlaying||AnimationMode.InAnimationMode()){EditorUtility.DisplayDialog("诊断","请退出Play模式并关闭Animation窗口的Preview。","确定");return;}
  var selected=Selection.activeGameObject;var actor=selected?selected.GetComponentInChildren<Animator>(true):null;
  if(!actor||!actor.avatar){EditorUtility.DisplayDialog("诊断","请选中PlayerArmature。","确定");return;}
  var log=new StringBuilder();log.AppendLine("Unity="+Application.unityVersion+"\nTime="+DateTime.Now.ToString("s"));
  log.AppendLine("Actor="+actor.name+" Avatar="+AssetDatabase.GetAssetPath(actor.avatar)+" Controller="+AssetDatabase.GetAssetPath(actor.runtimeAnimatorController));
  Directory.CreateDirectory(Dir);AssetDatabase.Refresh();Scene scene=default(Scene);
  try{
   scene=EditorSceneManager.NewPreviewScene();
   foreach(string source in new[]{"Assets/ShimakazeOriginal/shimakaze_original_85.fbx","Assets/ShimakazeOriginal/shimakaze_core_v2.fbx"}){
    log.AppendLine("\nSOURCE="+source+" EXISTS="+File.Exists(source));if(!File.Exists(source))continue;
    var hi=Idle(source);if(!hi){log.AppendLine("MISSING IDLE");continue;}
    string copy=Dir+"/Generic_"+Path.GetFileName(source);
    if(!File.Exists(copy)){if(!AssetDatabase.CopyAsset(source,copy))throw new Exception("Copy failed "+source);}
    var mi=(ModelImporter)AssetImporter.GetAtPath(copy);mi.animationType=ModelImporterAnimationType.Generic;mi.avatarSetup=ModelImporterAvatarSetup.CreateFromThisModel;mi.sourceAvatar=null;mi.importAnimation=true;mi.SaveAndReimport();
    var raw=Idle(copy);if(raw)Sample(log,copy,raw,"GENERIC "+source,scene);
    if(hi.isHumanMotion){Sample(log,source,hi,"SOURCE_HUMANOID "+source,scene);Sample(log,"Assets/未命名.fbx",hi,"TARGET_HUMANOID "+source,scene,actor.avatar);}
    else log.AppendLine("Source clip is not Humanoid");
   }
  }catch(Exception e){log.AppendLine("ERROR "+e);Debug.LogException(e);}
  finally{
   if(scene.IsValid())EditorSceneManager.ClosePreviewScene(scene);
   string report=Path.GetFullPath("ShimakazePoseDiagnostics.txt");File.WriteAllText(report,log.ToString(),Encoding.UTF8);
   Debug.Log("姿势诊断报告："+report);EditorUtility.DisplayDialog("诊断完成","报告已写入项目根目录 ShimakazePoseDiagnostics.txt。回复我“报告好了”即可；不要再更换控制器。","确定");
  }
 }
}
