using NUnit.Framework;
using UnityEditor;

namespace DreamGame.Tests
{
    public class BattleSetupTests
    {
        private const string BattlePath = "Assets/Scenes/Battle.unity";

        [Test]
        public void BattleStartsInLandscape()
        {
            var first = EditorBuildSettings.scenes[0];
            Assert.IsTrue(first.enabled);
            Assert.AreEqual(BattlePath, first.path);
            Assert.AreEqual(UIOrientation.AutoRotation, PlayerSettings.defaultInterfaceOrientation);
            Assert.IsTrue(PlayerSettings.allowedAutorotateToLandscapeLeft);
            Assert.IsTrue(PlayerSettings.allowedAutorotateToLandscapeRight);
            Assert.IsFalse(PlayerSettings.allowedAutorotateToPortrait);
            Assert.IsFalse(PlayerSettings.allowedAutorotateToPortraitUpsideDown);
        }
    }
}
