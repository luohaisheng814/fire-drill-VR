#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using FireSafety;

namespace FireSafety.EditorTools
{
    public static class Round53Recon
    {
        const string ScenePath = "Assets/Scenes/FireSafetyOffice.unity";
        const string OutPath = @"D:\43763\VR\summary\Logs\r53_recon.txt";

        [MenuItem("FireSafety/Round53 Recon")]
        public static void Run()
        {
            EditorSceneManager.OpenScene(ScenePath);
            var sb = new StringBuilder();
            sb.AppendLine("=== Round53 recon " + DateTime.Now + " ===");

            var dr = UnityEngine.Object.FindFirstObjectByType<DrillScenario>();
            sb.AppendLine("DrillScenario=" + (dr != null));
            if (dr != null)
            {
                sb.AppendLine("caseFire=" + P(dr.caseFire != null ? dr.caseFire.transform.position : Vector3.zero)
                              + " caseExt=" + (dr.caseExtinguisher != null ? dr.caseExtinguisher.name : "null")
                              + " tutorialExt=" + (dr.tutorialExtinguisher != null ? dr.tutorialExtinguisher.name : "null"));
                for (int i = 0; i < dr.ScenarioCount; i++)
                {
                    var s = dr.scenarios[i];
                    sb.AppendLine("scenario[" + i + "] " + s.shortName + " fire=" + P(s.fire != null ? s.fire.transform.position : Vector3.zero)
                                  + " ext=" + (s.extinguisher != null ? s.extinguisher.name : "null"));
                }
            }

            var exts = UnityEngine.Object.FindObjectsByType<Extinguisher>(FindObjectsSortMode.None);
            sb.AppendLine("--- extinguishers (" + exts.Length + ") ---");
            foreach (var e in exts)
            {
                sb.AppendLine(e.name + " pos=" + P(e.transform.position) + " active=" + e.gameObject.activeInHierarchy
                              + " kind=" + e.kind);
                var qp = e.quizPanel;
                if (qp != null)
                {
                    sb.AppendLine("  quiz set=" + qp.questionSetIndex + " count=" + (qp.questions != null ? qp.questions.Count : -1)
                                  + " q0=" + (qp.questions != null && qp.questions.Count > 0 ? qp.questions[0].question : "null"));
                    if (qp.questions != null)
                        foreach (var q in qp.questions) sb.AppendLine("    - " + q.question);
                }
            }

            // Objects whose world bounds intersect the north-wall band x -4.5..3.5, z 2.2..3.8, y 0..2.2
            var rends = UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
            sb.AppendLine("--- north band objects ---");
            int n = 0;
            foreach (var r in rends)
            {
                if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
                var b = r.bounds;
                if (b.max.x < -4.60f || b.min.x > 3.60f) continue;
                if (b.max.z < 2.20f || b.min.z > 3.85f) continue;
                if (b.max.y < 0.05f || b.min.y > 2.30f) continue;
                sb.AppendLine(r.name + " parent=" + (r.transform.parent != null ? r.transform.parent.name : "-")
                              + " center=" + P(b.center) + " size=" + P(b.size));
                if (++n > 120) break;
            }

            // Furniture / colliders near fire origin
            sb.AppendLine("--- colliders near case fire (-1.79,0.6,0.29) r=2.8 ---");
            var cols = UnityEngine.Object.FindObjectsByType<Collider>(FindObjectsSortMode.None);
            foreach (var c in cols)
            {
                if (!c.enabled || !c.gameObject.activeInHierarchy) continue;
                var b = c.bounds;
                float dx = Mathf.Max(0f, Mathf.Abs(b.center.x - (-1.79f)) - b.extents.x);
                float dz = Mathf.Max(0f, Mathf.Abs(b.center.z - 0.29f) - b.extents.z);
                if (Mathf.Sqrt(dx * dx + dz * dz) > 2.8f) continue;
                sb.AppendLine(c.name + " parent=" + (c.transform.parent != null ? c.transform.parent.name : "-")
                              + " center=" + P(b.center) + " size=" + P(b.size));
            }

            File.WriteAllText(OutPath, sb.ToString());
            Debug.Log("[R53] recon written " + OutPath);
        }

        static string P(Vector3 v) => "(" + v.x.ToString("F2") + "," + v.y.ToString("F2") + "," + v.z.ToString("F2") + ")";
    }
}
#endif
