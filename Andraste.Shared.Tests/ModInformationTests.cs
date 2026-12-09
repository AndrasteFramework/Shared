using System.Linq;
using Andraste.Shared.ModManagement;
using Andraste.Shared.ModManagement.Features;
using Andraste.Shared.ModManagement.Json.Features.Vfs;
using NUnit.Framework;

namespace Andraste.Shared.Tests
{
    [TestFixture]
    public class ModInformationTests
    {
        [Test]
        public void ParseSimpleModJson()
        {
            var simpleJson = TestUtil.FileAsString("ModInfos.simple-mod.json");
            var modInfo = ModInformationParser.ParseString(simpleJson);
            
            Assert.AreEqual("my-cool-mod", modInfo.Slug);
            Assert.AreEqual("My ©ool mod", modInfo.Name);
            Assert.AreEqual("This mod does things", modInfo.Description);
            Assert.AreEqual("0.0.1-beta-alpha-R23v10@deadbeef", modInfo.DisplayVersion);
            Assert.AreEqual(new[] {"me", "myself", "I"}, modInfo.Authors);
            Assert.IsNull(modInfo.Dependencies);
            Assert.IsEmpty(modInfo.Configurations);
        }

        [Test]
        public void ParseVfsBuiltinModJson()
        {
            var vfsJson = TestUtil.FileAsString("ModInfos.builtin-vfs.mod.json");
            var modInfo = ModInformationParser.ParseString(vfsJson);
            Assert.AreEqual(1, modInfo.Configurations.Count);
            Assert.AreEqual("default", modInfo.Configurations.Keys.First());
            var configuration = modInfo.Configurations["default"];
            Assert.AreEqual(1, configuration.Features.Count);
            Assert.AreEqual("andraste.builtin.vfs", configuration.Features.Keys.First());
            var feature = configuration.Features["andraste.builtin.vfs"];
            var vfs = (BuiltinVfsFeature)(new VFSFeatureParser().Parse(feature));
            Assert.AreEqual(1, vfs.Directories.Length);
            Assert.AreEqual(2, vfs.Files.Count);
            Assert.AreEqual("mod-contents/default/", vfs.Directories[0]);

            var entry0 = vfs.Files.ElementAt(0);
            var entry1 = vfs.Files.ElementAt(1);
            Assert.AreEqual("textures/cool-texture.png", entry0.Key);
            Assert.AreEqual("mod-contents/special/cool-texture.png", entry0.Value);
            Assert.AreEqual("textures/texture-not-found.png", entry1.Key);
            Assert.AreEqual("INTENTIONAL", entry1.Value);
        }
        
        [Test]
        public void ParseDependencies()
        {
            var simpleJson = TestUtil.FileAsString("ModInfos.dependencies-mod.json");
            var modInfo = ModInformationParser.ParseString(simpleJson);
            
            Assert.AreEqual("my-cool-mod", modInfo.Slug);
            Assert.AreEqual("My ©ool mod", modInfo.Name);
            Assert.AreEqual("This mod does things", modInfo.Description);
            Assert.AreEqual("0.0.1-beta-alpha-R23v10@deadbeef", modInfo.DisplayVersion);
            Assert.AreEqual(new[] {"me", "myself", "I"}, modInfo.Authors);
            Assert.IsEmpty(modInfo.Configurations);
            Assert.IsNotNull(modInfo.Dependencies);
            Assert.AreEqual(2, modInfo.Dependencies.Count);
            var dependency1 = modInfo.Dependencies.ElementAt(0);
            var dependency2 = modInfo.Dependencies.ElementAt(1);
            Assert.AreEqual("@andraste/d3d9", dependency1.Key);
            Assert.AreEqual("other-cool-mod", dependency2.Key);
            Assert.AreEqual(">=1.0.0", dependency1.Value);
            Assert.AreEqual("<0.8.0", dependency2.Value);
        }
    }
}