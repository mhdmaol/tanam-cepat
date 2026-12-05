using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using UnityEngine;

namespace TanamCepat.Services
{
    public static class PhotoPickerService
    {
        private static readonly Dictionary<string, Sprite> SpriteCache = new Dictionary<string, Sprite>();

        public static void PickAndSavePhoto(Action<string> onPhotoSaved)
        {
            string sourcePath = OpenNativeImagePanel();
            if (string.IsNullOrEmpty(sourcePath) || !File.Exists(sourcePath))
                return;

            try
            {
                string photosDir = Path.Combine(Application.persistentDataPath, "photos");
                if (!Directory.Exists(photosDir))
                    Directory.CreateDirectory(photosDir);

                string ext = Path.GetExtension(sourcePath);
                if (string.IsNullOrEmpty(ext))
                    ext = ".png";

                string destPath = Path.Combine(photosDir, $"{Guid.NewGuid():N}{ext}");
                File.Copy(sourcePath, destPath, true);
                onPhotoSaved?.Invoke(destPath);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[PhotoPickerService] Failed copying selected photo: {ex.Message}");
            }
        }

        public static Sprite LoadSpriteFromPath(string path)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
                return null;

            if (SpriteCache.TryGetValue(path, out Sprite cached) && cached != null)
                return cached;

            try
            {
                byte[] bytes = File.ReadAllBytes(path);
                var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (!tex.LoadImage(bytes))
                {
                    UnityEngine.Object.Destroy(tex);
                    return null;
                }

                tex.wrapMode = TextureWrapMode.Clamp;
                tex.filterMode = FilterMode.Bilinear;
                var sprite = Sprite.Create(
                    tex,
                    new Rect(0, 0, tex.width, tex.height),
                    new Vector2(0.5f, 0.5f),
                    100f);
                SpriteCache[path] = sprite;
                return sprite;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[PhotoPickerService] Failed loading image '{path}': {ex.Message}");
                return null;
            }
        }

        private static string OpenNativeImagePanel()
        {
#if UNITY_EDITOR
            return UnityEditor.EditorUtility.OpenFilePanel("Pilih Foto", "", "png,jpg,jpeg");
#elif UNITY_STANDALONE_WIN
            return OpenWindowsFileDialog();
#else
            return string.Empty;
#endif
        }

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        private struct OpenFileName
        {
            public int lStructSize;
            public IntPtr hwndOwner;
            public IntPtr hInstance;
            public string lpstrFilter;
            public string lpstrCustomFilter;
            public int nMaxCustFilter;
            public int nFilterIndex;
            public string lpstrFile;
            public int nMaxFile;
            public string lpstrFileTitle;
            public int nMaxFileTitle;
            public string lpstrInitialDir;
            public string lpstrTitle;
            public int Flags;
            public short nFileOffset;
            public short nFileExtension;
            public string lpstrDefExt;
            public IntPtr lCustData;
            public IntPtr lpfnHook;
            public string lpstrTemplateName;
            public IntPtr pvReserved;
            public int dwReserved;
            public int FlagsEx;
        }

        [DllImport("comdlg32.dll", SetLastError = true, CharSet = CharSet.Auto)]
        private static extern bool GetOpenFileName(ref OpenFileName ofn);

        private static string OpenWindowsFileDialog()
        {
            var ofn = new OpenFileName();
            ofn.lStructSize = Marshal.SizeOf(ofn);
            ofn.lpstrFilter = "Image Files (*.png;*.jpg;*.jpeg)\0*.png;*.jpg;*.jpeg\0All Files (*.*)\0*.*\0";
            ofn.lpstrFile = new string(new char[1024]);
            ofn.nMaxFile = ofn.lpstrFile.Length;
            ofn.lpstrFileTitle = new string(new char[256]);
            ofn.nMaxFileTitle = ofn.lpstrFileTitle.Length;
            ofn.lpstrTitle = "Pilih Foto";
            // OFN_EXPLORER | OFN_FILEMUSTEXIST | OFN_PATHMUSTEXIST | OFN_NOCHANGEDIR
            ofn.Flags = 0x00080000 | 0x00001000 | 0x00000800 | 0x00000008;

            if (GetOpenFileName(ref ofn))
                return ofn.lpstrFile.TrimEnd('\0');

            return string.Empty;
        }
#endif
    }
}
