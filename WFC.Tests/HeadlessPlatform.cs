#if !WINDOWS
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DrSounds.WFC.Tests
{
    /// <summary>Runs the tests without a display on macOS and Linux.</summary>
    [TestClass]
    public static class HeadlessPlatform
    {
        [AssemblyInitialize]
        public static void Initialize(TestContext _) =>
            Majorsilence.Forms.Backends.Platform.Backend = new Majorsilence.Forms.Headless.HeadlessPlatformBackend();
    }
}
#endif
