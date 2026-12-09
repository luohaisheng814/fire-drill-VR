// 第 59 轮侦查：房间墙体/门/家具包围盒、出口与集合点位置、现有路线锚点。
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using FireSafety;

namespace FireSafety.EditorTools
{
    public static class Round59Recon
    {
        public static void Run()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/FireSafetyOffice.unity");

            Debug.Log("[R59] ---- ExitDoor / RoomDoor ----");
            foreach (var d in Object.FindObjectsByType<ExitDoor>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                Debug.Log("[R59] ExitDoor " + d.name + " pos=" + d.transform.position.ToString("F2")
                          + " euler=" + d.transform.eulerAngles.ToString("F1") + " unlocked=" + d.IsUnlocked);
            foreach (var d in Object.FindObjectsByType<RoomDoor>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                Debug.Log("[R59] RoomDoor " + d.name + " pos=" + d.transform.position.ToString("F2"));

            Debug.Log("[R59] ---- 大包围盒（墙体/隔断/柜子，按 minX 排序，截前 60）----");
            var rows = new System.Collections.Generic.List<Row>();
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var b = r.bounds;
                if (b.size.x < 0.1f && b.size.y < 0.1f && b.size.z < 0.1f) continue;
                rows.Add(new Row { Name = r.name, Min = b.min, Max = b.max, Size = b.size });
            }
            rows.Sort((a, b) => a.Min.x.CompareTo(b.Min.x));
            for (int i = 0; i < Mathf.Min(60, rows.Count); i++)
            {
                var r = rows[i];
                Debug.Log("[R59] box " + r.Name + " min=" + r.Min.ToString("F2") + " max=" + r.Max.ToString("F2")
                          + " size=" + r.Size.ToString("F2"));
            }

            Debug.Log("[R59] ---- 路线锚点 ----");
            var anchors = GameObject.Find("RouteAnchors57");
            if (anchors != null)
            {
                foreach (Transform t in anchors.transform)
                    Debug.Log("[R59] anchor " + t.name + " pos=" + t.position.ToString("F2"));
            }

            var flow = Object.FindObjectOfType<DrillFlowDirector>();
            if (flow != null)
                Debug.Log("[R59] flow assemblyPoint=" + flow.assemblyPoint.ToString("F2")
                          + " radius=" + flow.assemblyRadius.ToString("F2"));
        }

        struct Row { public string Name; public Vector3 Min; public Vector3 Max; public Vector3 Size; }
    }
}
