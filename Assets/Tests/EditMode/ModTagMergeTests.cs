using CarX.Modding.Creator.Publishing;
using NUnit.Framework;
using UnityEngine;

namespace MapUploader.Tests
{
    public class ModTagMergeTests
    {
        private static readonly string[] s_required = { "Map" };
        private static readonly string[][] s_singleChoice = { new[] { "Map", "Mod" } };

        [Test]
        public void EntryWithoutTagsGetsRequiredOnes()
        {
            CollectionAssert.AreEqual(new[] { "Map" }, ModTagMerge.AddMissing(new string[0], s_required, s_singleChoice));
            CollectionAssert.AreEqual(new[] { "Map" }, ModTagMerge.AddMissing(null, s_required, null));
        }

        [Test]
        public void TagsPickedByAuthorAreKept()
        {
            CollectionAssert.AreEqual(new[] { "Drift", "Touge", "Map" },
                ModTagMerge.AddMissing(new[] { "Drift", "Touge" }, s_required, s_singleChoice));
        }

        [TestCase("Map")]
        [TestCase("map")]
        public void NothingIsSentWhenRequiredTagIsPresent(string existing)
        {
            Assert.IsNull(ModTagMerge.AddMissing(new[] { "Drift", existing }, s_required, s_singleChoice));
        }

        [Test]
        public void OtherTagOfSingleChoiceGroupIsNotReplaced()
        {
            Assert.IsNull(ModTagMerge.AddMissing(new[] { "Mod", "Visuals" }, s_required, s_singleChoice));
        }

        [Test]
        public void NothingIsSentWhenGameRequiresNoTags()
        {
            Assert.IsNull(ModTagMerge.AddMissing(new[] { "Drift" }, new string[0], s_singleChoice));
            Assert.IsNull(ModTagMerge.AddMissing(new[] { "Drift" }, null, null));
        }

        [Test]
        public void ProjectConfigSendsMapTag()
        {
            var config = Resources.Load<ModIoConfig>("CarX.Modding/ModIoConfig");

            Assert.IsNotNull(config);
            CollectionAssert.AreEqual(s_required, config.Tags);
        }
    }
}
