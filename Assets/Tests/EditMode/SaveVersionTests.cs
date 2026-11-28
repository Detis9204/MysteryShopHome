using System.IO;
using MysteryShop.Rules;
using MysteryShop.State;
using NUnit.Framework;

namespace MysteryShop.Tests
{
    // 저장 파일 형식 버전(2026-11-28, 02 저장): 버전 없는 예전 파일은 1로 읽고, 새 버전이 쓴 파일은 불러오지 않는다
    public class SaveVersionTests
    {
        string folder;

        [SetUp] public void SetUp() { folder = Path.Combine(Path.GetTempPath(), "mysteryshop_saveversion_" + System.Guid.NewGuid().ToString("N")); }
        [TearDown] public void TearDown() { if (Directory.Exists(folder)) Directory.Delete(folder, true); }

        [Test]
        public void 버전_없는_예전_파일도_불러온다()
        {
            var store = new SaveStore(folder);
            var state = new GameState();
            state.Wallet.Money = 123;
            store.Save("manual1", state);
            string path = Path.Combine(folder, "manual1.json");
            File.WriteAllText(path, File.ReadAllText(path).Replace("\"Version\": 1,", ""));
            Assert.AreEqual(123, store.Load("manual1").Wallet.Money);
            Assert.IsFalse(store.IsTooNew("manual1"));
        }

        [Test]
        public void 더_새로운_버전이_쓴_칸은_불러오지_않는다()
        {
            var store = new SaveStore(folder);
            store.Save("manual2", new GameState());
            string path = Path.Combine(folder, "manual2.json");
            File.WriteAllText(path, File.ReadAllText(path).Replace("\"Version\": 1,", $"\"Version\": {SaveStore.Version + 1},"));
            Assert.IsTrue(store.IsTooNew("manual2"));
            Assert.IsNull(store.Load("manual2"));
            var info = store.Info("manual2");
            Assert.IsTrue(info.Exists);
            Assert.IsTrue(info.TooNew);
        }
    }
}
