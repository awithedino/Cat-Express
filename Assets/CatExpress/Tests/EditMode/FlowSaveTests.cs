using System;
using System.IO;
using CatExpress.Core.Flow;
using CatExpress.Game;
using NUnit.Framework;

namespace CatExpress.Tests
{
    public sealed class FlowSaveTests
    {
        private string directory;
        private string path;

        [SetUp]
        public void SetUp()
        {
            directory = Path.Combine(Path.GetTempPath(), "CatExpressFlowTests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            path = Path.Combine(directory, "save.json");
        }

        [TearDown]
        public void TearDown() { if (Directory.Exists(directory)) Directory.Delete(directory, true); }

        [Test]
        public void SaveRoundTripsAndReplacesTheOldFile()
        {
            var store = new JsonFileSave(path);
            store.Save(new SaveData { hasLaunched = true, currentLevelId = "one" });
            store.Save(new SaveData { hasLaunched = true, currentLevelId = "two", playlistCompleted = true });
            var loaded = store.Load();
            Assert.That(loaded.version, Is.EqualTo(SaveData.CurrentVersion));
            Assert.That(loaded.hasLaunched, Is.True);
            Assert.That(loaded.currentLevelId, Is.EqualTo("two"));
            Assert.That(loaded.playlistCompleted, Is.True);
            Assert.That(File.Exists(path + ".tmp"), Is.False);
        }

        [Test]
        public void VersionZeroMigratesWithoutDiscardingProgress()
        {
            File.WriteAllText(path, "{\"version\":0,\"hasLaunched\":true,\"currentLevelId\":\"one\"}");
            var loaded = new JsonFileSave(path).Load();
            Assert.That(loaded.version, Is.EqualTo(SaveData.CurrentVersion));
            Assert.That(loaded.hasLaunched, Is.True);
            Assert.That(loaded.currentLevelId, Is.EqualTo("one"));
            Assert.That(loaded.playlistCompleted, Is.False);
        }

        [Test]
        public void CorruptFileIsPreservedAndFreshSaveReturned()
        {
            File.WriteAllText(path, "not json");
            var loaded = new JsonFileSave(path).Load();
            Assert.That(loaded.hasLaunched, Is.False);
            Assert.That(File.ReadAllText(path + ".corrupt"), Is.EqualTo("not json"));
        }

        [Test]
        public void NewerSaveIsNotOverwrittenOrTreatedAsCorrupt()
        {
            File.WriteAllText(path, "{\"version\":999}");
            Assert.Throws<NotSupportedException>(() => new JsonFileSave(path).Load());
            Assert.That(File.ReadAllText(path), Is.EqualTo("{\"version\":999}"));
            Assert.That(File.Exists(path + ".corrupt"), Is.False);
        }
    }
}
