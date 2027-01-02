using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace DreamGame.Tests
{
    public class BattleSceneTests
    {
        [UnityTest]
        public IEnumerator BattleLoadsWithOneCameraAndOneInputSystem()
        {
            yield return SceneManager.LoadSceneAsync("Battle");
            yield return null;

            Assert.AreEqual(1, Camera.allCamerasCount);
            Assert.IsTrue(Camera.main.orthographic);
            Assert.AreEqual(1, Object.FindObjectsOfType<AudioListener>().Length);
            Assert.IsTrue(Camera.main.GetComponent<AudioListener>().enabled);
            Assert.AreEqual(1, Object.FindObjectsOfType<EventSystem>().Length);
            Assert.IsNotNull(EventSystem.current.currentInputModule);

            Canvas.ForceUpdateCanvases();
            var safeArea = GameObject.Find("BattleCanvas/SafeArea").GetComponent<RectTransform>();
            var labels = safeArea.GetComponentsInChildren<Text>();
            Assert.AreEqual(2, labels.Length);
            foreach (var label in labels)
            {
                Assert.IsNotNull(label.font);
                Assert.IsNotEmpty(label.text);
                var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(safeArea, label.transform);
                Assert.IsTrue(safeArea.rect.Contains(bounds.min));
                Assert.IsTrue(safeArea.rect.Contains(bounds.max));
            }

            CheckLayout(1920, 1080, 0);
            CheckLayout(2340, 1080, 120);
            CheckLayout(1024, 768, 32);
        }

        private static void CheckLayout(int width, int height, int inset)
        {
            var root = GameObject.Find("BattleCanvas");
            var scaler = root.GetComponent<CanvasScaler>();
            Assert.AreEqual(CanvasScaler.ScaleMode.ScaleWithScreenSize, scaler.uiScaleMode);
            var reference = scaler.referenceResolution;
            float scale = Mathf.Pow(width / reference.x, 1 - scaler.matchWidthOrHeight)
                        * Mathf.Pow(height / reference.y, scaler.matchWidthOrHeight);

            // Simulate the available screen in canvas units without resizing the editor.
            root.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            var canvas = (RectTransform)root.transform;
            canvas.sizeDelta = new Vector2(width, height) / scale;
            var area = (RectTransform)canvas.Find("SafeArea");
            area.anchorMin = new Vector2((float)inset / width, 0);
            area.anchorMax = new Vector2(1 - area.anchorMin.x, 1);
            canvas.ForceUpdateRectTransforms();

            var top = area.Find("TopPanel");
            var energy = RectTransformUtility.CalculateRelativeRectTransformBounds(area, top.Find("Energy"));
            var timer = RectTransformUtility.CalculateRelativeRectTransformBounds(area, top.Find("Timer"));
            Assert.GreaterOrEqual(energy.min.x, area.rect.xMin);
            Assert.Less(energy.max.x, timer.min.x);
            Assert.LessOrEqual(timer.max.x, area.rect.xMax);
            Assert.AreEqual(area.rect.center.x, timer.center.x, 0.1f);
            foreach (var label in top.GetComponentsInChildren<Text>())
            {
                Assert.LessOrEqual(label.preferredWidth, label.rectTransform.rect.width);
                Assert.LessOrEqual(label.preferredHeight, label.rectTransform.rect.height);
            }
        }

        [UnityTest]
        public IEnumerator SampleSceneStillLoads()
        {
            yield return SceneManager.LoadSceneAsync("SampleScene");
            Assert.AreEqual("SampleScene", SceneManager.GetActiveScene().name);
            Assert.IsNotNull(Camera.main);
        }
    }
}
