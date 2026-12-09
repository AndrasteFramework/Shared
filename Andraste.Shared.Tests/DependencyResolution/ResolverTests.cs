using System.Collections.Generic;
using System.Linq;
using Andraste.Shared.ModManagement.DependencyResolution;
using NUnit.Framework;
using Semver;

namespace Andraste.Shared.Tests.DependencyResolution
{
    [TestFixture]
    public class ResolverTests
    {
        [Test]
        public void ParseDependencyEntries()
        {
            var dependencies = new Dictionary<string, string>
            {
                { "foo", "~1.2.3" },
                { "bar", ">1.0.2" },
                { "baz", ">1.0.2 <=2.3.4" },
                { "boo", "2.0.1" },
                { "qux", "<1.0.0 || >=2.3.1 <2.4.5 || >=2.5.2 <3.0.0" },
                { "thr", "3.3.x" },
                //{ "filedep", "file:sub-module"}
            };

            foreach (var entry in dependencies)
            {
                Assert.DoesNotThrow(() => DependencyResolver.ParseDependency("bar", entry));
                var requirement = DependencyResolver.ParseDependency("bar", entry);
                Assert.AreSame(requirement.TargetSlug, entry.Key);
            }

            // Assert some basic semver, but we don't have to re-unit test SemVer.Net
            var req3 = DependencyResolver.ParseDependency("bar", dependencies.ElementAt(3));
            var req2 = DependencyResolver.ParseDependency("bar", dependencies.ElementAt(2));
            
            Assert.True(req3.IsSatisfiedBy(new SemVersion(2, 0, 1)));
            Assert.False(req3.IsSatisfiedBy(new SemVersion(2, 0, 2)));
            Assert.True(req2.IsSatisfiedBy(new SemVersion(2, 3, 4)));
            Assert.False(req2.IsSatisfiedBy(new SemVersion(2, 3, 5)));
            Assert.True(req2.IsSatisfiedBy(new SemVersion(1, 0, 3)));
            Assert.False(req2.IsSatisfiedBy(new SemVersion(1, 0, 2)));
        }

        [Test]
        public void ContradictingEntries()
        {
            var availableMods = new Dictionary<string, SemVersion> {{ "foo", SemVersion.Parse("1.0.0") }};
            var dependencies1 = new Dictionary<string, string> { { "foo", ">1.0.0" } };
            var dependencies2 = new Dictionary<string, string> { { "foo", "=1.0.0" } };

            var resolved1 = DependencyResolver.ParseDependency("bar", dependencies1.First());
            var resolved2 = DependencyResolver.ParseDependency("bar", dependencies2.First());
            var requirements = new List<IDependencyVersionRequirement> { resolved1, resolved2 };
            
            // TODO: This should be an unresolvable problem.
            var errors = DependencyResolver.ValidateRequirementsSimple(availableMods, requirements);
            Assert.That(errors.Count, Is.EqualTo(1));
            Assert.AreEqual(RequirementViolation.Type.WrongVersion, errors[0].ViolationType);
            Assert.AreEqual("bar has been disabled because foo is not in the required version range >1.0.0.", errors[0].Message);
            Assert.AreEqual("bar", errors[0].SourceSlug);
            Assert.AreEqual("foo", errors[0].TargetSlug);
            //DependencyResolver.ValidateRequirementFulfillment(null, requirements);
        }
        
        [Test]
        public void DeriveTheRightVersion()
        {
            var availableMods = new Dictionary<string, SemVersion> {{ "foo", SemVersion.Parse("1.1.0") }};
            var dependencies1 = new Dictionary<string, string> { { "foo", ">1.0.0" } };
            var dependencies2 = new Dictionary<string, string> { { "foo", ">=1.0.0" } };

            var resolved1 = DependencyResolver.ParseDependency("bar", dependencies1.First());
            var resolved2 = DependencyResolver.ParseDependency("bar", dependencies2.First());
            var requirements = new List<IDependencyVersionRequirement> { resolved1, resolved2 };
            
            // TODO: Expecting 1.0.1 (if that's a thing)
            Assert.True(DependencyResolver.ValidateRequirementsSimple(availableMods, requirements).Count == 0);
            //DependencyResolver.ValidateRequirementFulfillment(null, requirements);
        }

        [Test]
        public void ValidateSimple()
        {
            var availableMods = new Dictionary<string, SemVersion> {{ "foo", SemVersion.Parse("1.0.0") }};
            var dependencies1 = DependencyResolver.ParseDependency("bar", new KeyValuePair<string, string>("foo", ">1.0.0"));
            var dependencies2 = DependencyResolver.ParseDependency("baz", new KeyValuePair<string, string>("foo", ">=1.0.0"));
            var errors1 = DependencyResolver.ValidateRequirementsSimple(availableMods, new List<IDependencyVersionRequirement> { dependencies1 });
            Assert.AreEqual(1, errors1.Count);
            Assert.AreEqual(RequirementViolation.Type.WrongVersion, errors1[0].ViolationType);
            Assert.AreEqual("bar has been disabled because foo is not in the required version range >1.0.0.", errors1[0].Message);
            Assert.AreEqual("bar", errors1[0].SourceSlug);
            Assert.AreEqual("foo", errors1[0].TargetSlug);
            Assert.AreEqual(0, DependencyResolver.ValidateRequirementsSimple(availableMods, new List<IDependencyVersionRequirement> { dependencies2 }).Count);
        }

        [Test]
        public void ValidateSimpleTransitiveFailure()
        {
            var availableMods = new Dictionary<string, SemVersion> {{ "foo", SemVersion.Parse("1.0.0") }, { "bar", SemVersion.Parse("2.0.0") }};
            var dependenciesFoo = DependencyResolver.ParseDependency("foo", new KeyValuePair<string, string>("bar", "=2.0.0"));
            var dependenciesBar = DependencyResolver.ParseDependency("bar", new KeyValuePair<string, string>("not-available", "1.0.0"));
            var requirements = new List<IDependencyVersionRequirement> { dependenciesFoo, dependenciesBar };
            var errors = DependencyResolver.ValidateRequirementsSimple(availableMods, requirements);
            Assert.AreEqual(2, errors.Count);
            Assert.AreEqual(RequirementViolation.Type.Missing, errors[0].ViolationType);
            Assert.AreEqual("bar has been disabled because it depends on the missing mod not-available", errors[0].Message);
            Assert.AreEqual("bar", errors[0].SourceSlug);
            Assert.AreEqual("not-available", errors[0].TargetSlug);
            Assert.AreEqual(RequirementViolation.Type.AlreadyDisabled, errors[1].ViolationType);
            Assert.AreEqual("foo has been disabled because it depends on bar that has been disabled due to violations.", errors[1].Message);
            Assert.AreEqual("foo", errors[1].SourceSlug);
            Assert.AreEqual("bar", errors[1].TargetSlug);
        }

        [Test]
        public void ViolationConcerns()
        {
            var violation1 =
                new RequirementViolation(RequirementViolation.Type.Missing, "foo", "bar", "");
            var violation2 =
                new RequirementViolation(RequirementViolation.Type.WrongVersion, "foo", "bar", "ABC");
            
            Assert.True(violation1.Concerns("foo", "bar"));
            Assert.True(violation2.Concerns("foo", "bar"));
        }
    }
}