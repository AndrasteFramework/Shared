using System.IO;
using System.Reflection;

namespace Andraste.Shared.Tests
{
    public static class TestUtil
    {
        public static string FileAsString(string file)
        {
            var assembly = Assembly.GetExecutingAssembly();
            using (var stream = assembly.GetManifestResourceStream($"Andraste.Shared.Tests.Data.{file}"))
            using (var reader = new StreamReader(stream))
            {
                return reader.ReadToEnd();
            }
        }
    }
}