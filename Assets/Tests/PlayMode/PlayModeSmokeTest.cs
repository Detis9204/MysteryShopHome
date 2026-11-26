using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace MysteryShop.Tests
{
    // M0 완료 기준: 프로젝트가 플레이 모드에서 실제로 돌아가는지 확인한다.
    public class PlayModeSmokeTest
    {
        [UnityTest]
        public IEnumerator 플레이_모드에서_프레임이_진행된다()
        {
            int startFrame = Time.frameCount;
            yield return null;
            yield return null;

            Assert.IsTrue(Application.isPlaying);
            Assert.Greater(Time.frameCount, startFrame);
        }
    }
}
