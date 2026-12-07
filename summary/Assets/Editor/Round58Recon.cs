// 第 58 轮侦查：XROrigin 名称 / 相机层级 / 烟区 / 四台灭火器位置。
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Unity.XR.CoreUtils;
using FireSafety;

namespace FireSafety.EditorTools
{
    public static class Round58Recon
    {
        public static void Run()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/FireSafetyOffice.unity");

            Debug.Log("[R58] ---- XROrigin ----");
            foreach (var rig in Object.FindObjectsByType<XROrigin>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                Debug.Log("[R58] rig name=" + rig.name + " root=" + (rig.Origin != null ? rig.Origin.name : "null")
                          + " cam=" + (rig.Camera != null ? rig.Camera.name + " localY=" + rig.Camera.transform.localPosition.y.ToString("F2") : "null")
                          + " pos=" + rig.transform.position.ToString("F2"));
            }

            Debug.Log("[R58] ---- Camera ----");
            foreach (var cam in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                Debug.Log("[R58] cam " + cam.name + " main=" + (cam == Camera.main) + " pos=" + cam.transform.position.ToString("F2")
                          + " parent=" + (cam.transform.parent != null ? cam.transform.parent.name : "null"));

            Debug.Log("[R58] ---- SmokeZone ----");
            foreach (var z in Object.FindObjectsByType<SmokeZone>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                Debug.Log("[R58] zone " + z.name + " autoFollow=" + z.autoFollow + " counts=" + z.countsForDamage
                          + " emitters=" + z.emitterCount + " start=" + z.start.ToString("F2") + " end=" + z.end.ToString("F2"));
            }

            Debug.Log("[R58] ---- Extinguisher ----");
            foreach (var e in Object.FindObjectsByType<Extinguisher>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                Debug.Log("[R58] ext " + e.name + " pos=" + e.transform.position.ToString("F2")
                          + " activeSelf=" + e.gameObject.activeSelf + " kind=" + e.kind);
            }

            var c = Object.FindFirstObjectByType<ExtinguisherCompliance>(FindObjectsInactive.Include);
            Debug.Log("[R58] compliance=" + (c != null ? c.name : "missing"));
        }
    }
}