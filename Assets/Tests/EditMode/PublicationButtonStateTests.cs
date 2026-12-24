using Editor;
using NUnit.Framework;

namespace MapUploader.Tests
{
    public class PublicationButtonStateTests
    {
        private const string PageUrl = "https://mod.io/g/carx-dro2/m/my-map";

        [Test]
        public void MapWithoutPublicationCreatesOne()
        {
            PublicationButtonState state = PublicationButtonState.Resolve(
                hasPublication: false, pageUrl: string.Empty, isBuildReady: true, isBusy: false, isSignedIn: true);

            Assert.IsFalse(state.OpensPage);
            Assert.IsTrue(state.IsEnabled);
        }

        [TestCase(false, false, true, TestName = "CreateNeedsCurrentBuild")]
        [TestCase(true, true, true, TestName = "CreateWaitsForRunningOperation")]
        [TestCase(true, false, false, TestName = "CreateNeedsSignIn")]
        public void CreateIsUnavailable(bool isBuildReady, bool isBusy, bool isSignedIn)
        {
            PublicationButtonState state = PublicationButtonState.Resolve(
                hasPublication: false, pageUrl: string.Empty, isBuildReady, isBusy, isSignedIn);

            Assert.IsFalse(state.OpensPage);
            Assert.IsFalse(state.IsEnabled);
        }

        [Test]
        public void MapWithPublicationOpensItsPageEvenWhenBuildIsStale()
        {
            PublicationButtonState state = PublicationButtonState.Resolve(
                hasPublication: true, PageUrl, isBuildReady: false, isBusy: false, isSignedIn: true);

            Assert.IsTrue(state.OpensPage);
            Assert.IsTrue(state.IsEnabled);
        }

        [TestCase("")]
        [TestCase(null)]
        public void UnknownPageAddressNeverFallsBackToCreating(string pageUrl)
        {
            PublicationButtonState state = PublicationButtonState.Resolve(
                hasPublication: true, pageUrl, isBuildReady: true, isBusy: false, isSignedIn: true);

            Assert.IsTrue(state.OpensPage);
            Assert.IsFalse(state.IsEnabled);
        }
    }
}
