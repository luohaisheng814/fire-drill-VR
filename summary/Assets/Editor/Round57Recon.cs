// 第 57 轮：一次性侦查 —— 把办公室内所有可能挡路的渲染体包围盒导出，
// 用于给「电气 / 茶水间」两条撤离路线选火源、阻挡与锚点，避免把火放进桌子里。
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace FireSafety.EditorTools
{
    public static class Round57Recon
    {
        const string ScenePath = "Assets/Scenes/FireSafetyOffice.unity";
        const string OutPath = @"D:\43763\VR\summary\Logs\r57_recon.txt";

        public static void Run()
        {
            EditorSceneManager.OpenScene(ScenePath);
            var sb = new StringBuilder();
            sb.AppendLine("[R57] 办公室内渲染体包围盒（x -7..7.6, z -4.2..4.2，高度 < 2.6，排除特效/UI）");

            var rows = new List<string>();
            foreach (var r in UnityEngine.Object.FindObjectsOfType<Renderer>(true))
            {
                if (r == null) continue;
                var t = r.transform;
                if (t.GetComponent<ParticleSystem>() != null) continue;
                if (t.GetComponentInParent<Canvas>() != null) continue;
                if (t.GetComponent<Light>() != null) continue;
                var b = r.bounds;
                if (b.size.y < 0.02f) continue;
                if (b.center.x < -7f || b.center.x > 7.6f) continue;
                if (b.center.z < -4.2f || b.center.z > 4.2f) continue;
                if (b.max.y > 2.75f && b.min.y > 2.6f) continue;  // 天花板
                string n = t.name;
                if (n.StartsWith("Wall_") || n.Contains("wall_")) continue; // 墙已单独确认
                string line = string.Format("{0,-34} c=({1:F2},{2:F2},{3:F2}) size=({4:F2},{5:F2},{6:F2}) x[{7:F2},{8:F2}] z[{9:F2},{10:F2}] y[{11:F2},{12:F2}]",
                    n, b.center.x, b.center.y, b.center.z, b.size.x, b.size.y, b.size.z,
                    b.min.x, b.max.x, b.min.z, b.max.z, b.min.y, b.max.y);
                rows.Add(line);
            }
            rows.Sort();
            foreach (var l in rows) sb.AppendLine(l);

            sb.AppendLine();
            sb.AppendLine("[R57] 现有路线对象");
            foreach (var n in new[] { "PaperRouteScenario", "PaperRouteAnchors", "HelpRequestSign", "Extinguisher04_RouteStand" })
            {
                var go = GameObject.Find(n);
                sb.AppendLine(n + " = " + (go != null ? go.transform.position.ToString("F2") : "null"));
            }
            var pr = UnityEngine.Object.FindFirstObjectByType<PaperRouteScenario>(FindObjectsInactive.Include);
            if (pr != null)
            {
                sb.AppendLine("paper profile: split=" + (pr.splitPoint != null ? pr.splitPoint.position.ToString("F2") : "null")
                    + " fires=" + (pr.routeFires != null ? string.Join(",", pr.routeFires.Select(f => f != null ? f.name : "null")) : "null"));
            }

            var sc = UnityEngine.Object.FindFirstObjectByType<DrillScenario>(FindObjectsInactive.Include);
            if (sc != null && sc.scenarios != null)
            {
                sb.AppendLine();
                sb.AppendLine("[R57] 三情景");
                for (int i = 0; i < sc.scenarios.Length; i++)
                {
                    var s = sc.scenarios[i];
                    sb.AppendLine("  [" + i + "] " + s.shortName + " fire=" + (s.fire != null ? s.fire.transform.position.ToString("F2") : "null")
                        + " skipEvac=" + s.skipEvacuation + " kind=" + s.extinguisherKind
                        + " ext=" + (s.extinguisher != null ? s.extinguisher.name : "null")
                        + " extHome=" + s.extinguisherHome.ToString("F2")
                        + " point=" + (s.extinguishPoint != null ? s.extinguishPoint.position.ToString("F2") : "null"));
                }
            }

            File.WriteAllText(OutPath, sb.ToString(), Encoding.UTF8);
            Debug.Log("[R57] recon 写入 " + OutPath + "，行数=" + rows.Count);
            EditorApplication.Exit(0);
        }
    }
}
