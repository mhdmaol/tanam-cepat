using System;
using System.IO;
using TanamCepat.UI;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Video;

namespace TanamCepat.Editor
{
    public static class TanamCepatWebGLBuilder
    {
        private const string ShaderFolder = "Assets/Resources/Minecraft/Shaders";
        private const string MainScenePath = "Assets/Scenes/Main.unity";
        private const string EditorVideoClipPath = "Assets/Videos/animasi_minecraft_mata_kuliah_animul.mp4";
        private const string WebGlOutputDir = "Builds/WebGL";

        [MenuItem("Tanam Cepat/Build WebGL (itch.io)")]
        public static void BuildWebGL()
        {
            EnsureShaderReferenceMaterials();

            Scene scene = EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);
            VideoClip editorClip = AssetDatabase.LoadAssetAtPath<VideoClip>(EditorVideoClipPath);

            try
            {
                // Keep Main.unity lightweight in WebGL by clearing both controller & VideoPlayer component clips
                bool modified = false;
                var vpc = UnityEngine.Object.FindObjectOfType<VideoPlayerController>(true);
                if (vpc != null && vpc.videoClip != null)
                {
                    vpc.videoClip = null;
                    EditorUtility.SetDirty(vpc);
                    modified = true;
                }

                foreach (var vp in UnityEngine.Object.FindObjectsOfType<VideoPlayer>(true))
                {
                    if (vp != null && vp.clip != null)
                    {
                        vp.clip = null;
                        EditorUtility.SetDirty(vp);
                        modified = true;
                    }
                }

                if (modified)
                    EditorSceneManager.SaveScene(scene);

                ConfigureWebGlPlayerSettings();

                string fullOutputDir = Path.GetFullPath(WebGlOutputDir);
                if (Directory.Exists(fullOutputDir))
                    Directory.Delete(fullOutputDir, true);
                Directory.CreateDirectory(fullOutputDir);

                var buildOptions = new BuildPlayerOptions
                {
                    scenes = new[] { MainScenePath },
                    locationPathName = fullOutputDir,
                    target = BuildTarget.WebGL,
                    options = BuildOptions.None
                };

                BuildReport report = BuildPipeline.BuildPlayer(buildOptions);
                BuildSummary summary = report.summary;
                Debug.Log($"[TanamCepatWebGLBuilder] Build result={summary.result}, size={summary.totalSize}, errors={summary.totalErrors}, warnings={summary.totalWarnings}");

                if (summary.result != BuildResult.Succeeded)
                    throw new Exception($"WebGL build failed: {summary.result} (errors: {summary.totalErrors})");
            }
            finally
            {
                if (editorClip != null)
                {
                    Scene restoredScene = EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);
                    bool restored = false;
                    var vpcAfter = UnityEngine.Object.FindObjectOfType<VideoPlayerController>(true);
                    if (vpcAfter != null && vpcAfter.videoClip != editorClip)
                    {
                        vpcAfter.videoClip = editorClip;
                        EditorUtility.SetDirty(vpcAfter);
                        restored = true;
                    }

                    foreach (var vpAfter in UnityEngine.Object.FindObjectsOfType<VideoPlayer>(true))
                    {
                        if (vpAfter != null && vpAfter.clip != editorClip)
                        {
                            vpAfter.clip = editorClip;
                            EditorUtility.SetDirty(vpAfter);
                            restored = true;
                        }
                    }

                    if (restored)
                        EditorSceneManager.SaveScene(restoredScene);
                }
            }
        }

        private static void EnsureShaderReferenceMaterials()
        {
            if (!Directory.Exists(ShaderFolder))
                Directory.CreateDirectory(ShaderFolder);

            Shader stdShader = Shader.Find("Standard");
            if (stdShader != null)
            {
                string stdPath = Path.Combine(ShaderFolder, "MatRef_Standard.mat").Replace("\\", "/");
                var stdMat = AssetDatabase.LoadAssetAtPath<Material>(stdPath);
                if (stdMat == null)
                {
                    stdMat = new Material(stdShader);
                    if (stdMat.HasProperty("_Glossiness")) stdMat.SetFloat("_Glossiness", 0f);
                    if (stdMat.HasProperty("_Metallic")) stdMat.SetFloat("_Metallic", 0f);
                    AssetDatabase.CreateAsset(stdMat, stdPath);
                }
                else
                {
                    stdMat.shader = stdShader;
                    if (stdMat.HasProperty("_Glossiness")) stdMat.SetFloat("_Glossiness", 0f);
                    if (stdMat.HasProperty("_Metallic")) stdMat.SetFloat("_Metallic", 0f);
                    EditorUtility.SetDirty(stdMat);
                }
            }

            Shader cutoutShader = Shader.Find("Unlit/Transparent Cutout");
            if (cutoutShader != null)
            {
                string cutoutPath = Path.Combine(ShaderFolder, "MatRef_UnlitCutout.mat").Replace("\\", "/");
                var cutMat = AssetDatabase.LoadAssetAtPath<Material>(cutoutPath);
                if (cutMat == null)
                {
                    cutMat = new Material(cutoutShader);
                    AssetDatabase.CreateAsset(cutMat, cutoutPath);
                }
                else
                {
                    cutMat.shader = cutoutShader;
                    EditorUtility.SetDirty(cutMat);
                }
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        private static void ConfigureWebGlPlayerSettings()
        {
            PlayerSettings.productName = "Tanam Cepat";
            PlayerSettings.defaultWebScreenWidth = 460;
            PlayerSettings.defaultWebScreenHeight = 820;
            PlayerSettings.runInBackground = true;

            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.template = "PROJECT:TanamCepat";
            PlayerSettings.WebGL.memorySize = 256;
        }
    }
}
