using System.Collections.Generic;
using System.IO;
using System.Linq;
using Lumo.Core;
using NUnit.Framework;

namespace Lumo.Core.Tests
{
    /// <summary>Every shipped level must parse, follow the rules, and carry the solver's par.</summary>
    public class LevelCorpusTests
    {
        static IEnumerable<string> LevelFiles()
        {
            var root = LevelCorpus.FindLevelsRoot(Directory.GetCurrentDirectory());
            return LevelCorpus.FindLevelFiles(root);
        }

        [Test]
        public void CorpusIsNotEmpty()
        {
            Assert.IsNotEmpty(LevelFiles());
        }

        [TestCaseSource(nameof(LevelFiles))]
        public void LevelIsValid(string path)
        {
            var result = LevelCorpus.ValidateFile(path, writePar: false);

            Assert.IsNull(result.ParseError, result.ParseError);
            Assert.IsTrue(result.Report.IsValid, string.Join("; ", result.Report.Errors));
            Assert.GreaterOrEqual(result.Report.Level.Par, 0, "par must be written; run the level validator with --write");
        }

        [Test]
        public void FileNamesMatchIds()
        {
            foreach (var path in LevelFiles())
            {
                var level = LevelJson.Parse(File.ReadAllText(path));
                Assert.AreEqual(level.Id, Path.GetFileNameWithoutExtension(path), path);
                Assert.AreEqual(level.Id.Substring(0, 2), Path.GetFileName(Path.GetDirectoryName(path)), path);
            }
        }

        [Test]
        public void IdsAreUnique()
        {
            var ids = LevelFiles().Select(p => LevelJson.Parse(File.ReadAllText(p)).Id).ToList();
            CollectionAssert.AllItemsAreUnique(ids);
        }
    }
}
