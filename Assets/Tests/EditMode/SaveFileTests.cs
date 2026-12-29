using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace BanhMi.Tests
{
    public class SaveFileTests
    {
        private string previousFolder;

        [SetUp]
        public void SetUp()
        {
            previousFolder = SaveFile.FolderOverride;
            SaveFile.FolderOverride = Path.Combine(Application.temporaryCachePath, "BanhMiSaveFileTests");
            SaveFile.Delete();
        }

        [TearDown]
        public void TearDown()
        {
            SaveFile.Delete();
            SaveFile.FolderOverride = previousFolder;
        }

        private static SaveData Sample(int money)
        {
            var data = new SaveData { money = money, day = 3, phase = GamePhase.Report, tutorialStage = TutorialStage.Done };
            data.inventory.Add(new StockEntry { id = "pork", quantity = 7 });
            data.upgrades.Add("bigger_sign");
            data.report.revenue = 25000;
            return data;
        }

        [Test]
        public void WrittenData_ComesBackUnchanged()
        {
            Assert.IsNull(SaveFile.Read());
            Assert.IsTrue(SaveFile.Write(Sample(12345)));
            Assert.AreEqual(JsonUtility.ToJson(Sample(12345)), JsonUtility.ToJson(SaveFile.Read()));
        }

        [Test]
        public void DamagedFile_FallsBackToTheBackup()
        {
            SaveFile.Write(Sample(1000));
            SaveFile.Write(Sample(2000));
            File.WriteAllText(SaveFile.FilePath, "{ \"money\": 20");
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("unreadable save"));
            Assert.AreEqual(1000, SaveFile.Read().money);
        }

        [Test]
        public void UnknownVersion_IsIgnored()
        {
            SaveData data = Sample(1);
            data.version = SaveData.CurrentVersion + 1;
            SaveFile.Write(data);
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("unknown version"));
            Assert.IsNull(SaveFile.Read());
        }
    }
}
