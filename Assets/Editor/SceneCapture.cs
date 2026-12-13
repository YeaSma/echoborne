using System;
using System.Collections.Generic;
using System.IO;
using Echoborne.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using NVector2 = System.Numerics.Vector2;

namespace Echoborne.EditorTools
{
    // Arena sahnesinin oyun kamerası açısından bir PNG görüntüsünü alır (README görselleri ve kontrol için).
    // Batch: Unity -batchmode -projectPath . -executeMethod Echoborne.EditorTools.SceneCapture.CaptureBatch -captureOut <dosya.png>
    public static class SceneCapture
    {
        public static void CaptureBatch()
        {
            try
            {
                string outPath = ArgValue("-captureOut") ?? "Temp/arena.png";
                string scene = ArgValue("-captureScene") ?? ArenaSceneBuilder.ScenePath;
                // -capturePlayers "x,z;x,z": oyuncuyu bu noktalara koyup her biri için ayrı görüntü (_0, _1 ...)
                string spots = ArgValue("-capturePlayers");
                if (string.IsNullOrEmpty(spots))
                    Capture(scene, outPath, 1600, 900, null);
                else
                {
                    string[] list = spots.Split(';');
                    for (int i = 0; i < list.Length; i++)
                    {
                        string[] xz = list[i].Split(',');
                        Vector3 pos = new Vector3(float.Parse(xz[0], System.Globalization.CultureInfo.InvariantCulture), 0f,
                            float.Parse(xz[1], System.Globalization.CultureInfo.InvariantCulture));
                        string file = Path.Combine(Path.GetDirectoryName(outPath) ?? "", Path.GetFileNameWithoutExtension(outPath) + "_" + i + ".png");
                        Capture(scene, file, 1600, 900, pos);
                    }
                }
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        public static void Capture(string scenePath, string outPath, int width, int height, Vector3? playerAt = null)
        {
            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            Camera cam = Camera.main;
            PlayerController player = UnityEngine.Object.FindAnyObjectByType<PlayerController>();
            if (cam == null || player == null)
                throw new InvalidOperationException("Kamera ya da oyuncu yok.");
            if (playerAt.HasValue)
                player.transform.position = playerAt.Value; // sahne kaydedilmez, yalnız görüntü için

            // CameraRig'in oyunda vereceği konumu aynı hesapla kur
            List<NVector2> enemies = new List<NVector2>();
            foreach (Damageable d in UnityEngine.Object.FindObjectsByType<Damageable>(FindObjectsSortMode.None))
                if (d.Team == Team.Enemy)
                    enemies.Add(new NVector2(d.transform.position.x, d.transform.position.z));
            Vector3 p = player.transform.position;
            CameraFrame frame = CameraFraming.Compute(new NVector2(p.x, p.z), enemies, CameraFramingSettings.Default);
            Vector3 focus = new Vector3(frame.Focus.X, p.y + 1f, frame.Focus.Y);
            Quaternion rot = Quaternion.Euler(40f, 0f, 0f);
            cam.transform.SetPositionAndRotation(focus - rot * Vector3.forward * frame.Distance, rot);
            cam.fieldOfView = 40f;

            RenderTexture rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            rt.antiAliasing = 4;
            RenderTexture prevTarget = cam.targetTexture;
            RenderTexture prevActive = RenderTexture.active;
            try
            {
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                Texture2D tex = new Texture2D(width, height, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                tex.Apply();
                string dir = Path.GetDirectoryName(Path.GetFullPath(outPath));
                Directory.CreateDirectory(dir);
                File.WriteAllBytes(outPath, tex.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(tex);
                Debug.Log("[SceneCapture] Kaydedildi: " + outPath);
            }
            finally
            {
                cam.targetTexture = prevTarget;
                RenderTexture.active = prevActive;
                rt.Release();
                UnityEngine.Object.DestroyImmediate(rt);
            }
        }

        private static string ArgValue(string name)
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i] == name)
                    return args[i + 1];
            return null;
        }
    }
}
