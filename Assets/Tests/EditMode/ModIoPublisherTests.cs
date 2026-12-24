using System;
using System.Reflection;
using System.Runtime.Serialization;
using NUnit.Framework;

namespace MapUploader.Tests
{
    /// <summary>
    /// The parts of the mod.io publisher that depend on plugin internals or on server texts. Everything is reached by
    /// reflection: the publisher compiles only while the plugin is in the project.
    /// </summary>
    public class ModIoPublisherTests
    {
        private const string PageUrl = "https://mod.io/g/carx-dro2/m/my-map";
        private const BindingFlags AnyMember =
            BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        [Test]
        public void PageAddressIsReadFromThePlugin()
        {
            Type modType = RequireType("Modio.Mods.Mod, Modio");
            MethodInfo getUrl = RequireType(
                    "CarX.Modding.Creator.Publishing.ModIo.ModIoPageUrl, CarX.Modding.Creator.Publishing.ModIo")
                .GetMethod("Get", AnyMember);

            object mod = FormatterServices.GetUninitializedObject(modType);
            Assert.AreEqual(string.Empty, getUrl.Invoke(null, new[] { mod }), "a mod that has not been read yet");

            PropertyInfo modObjectProperty = modType.GetProperty("LastModObject", AnyMember);
            object modObject = Activator.CreateInstance(modObjectProperty.PropertyType);
            modObjectProperty.PropertyType.GetField("ProfileUrl", AnyMember).SetValue(modObject, PageUrl);
            modObjectProperty.GetSetMethod(true).Invoke(mod, new[] { modObject });

            Assert.AreEqual(PageUrl, getUrl.Invoke(null, new[] { mod }));
        }

        [Test]
        public void RefusalByGameRuleQuotesTheServer()
        {
            string message = Describe(29200, "UGC type must be selected!");

            StringAssert.Contains("a rule that the game's owner set up on mod.io rejected it", message);
            StringAssert.Contains("\"UGC type must be selected!\"", message);
            StringAssert.Contains("29200", message);
        }

        [Test]
        public void OtherErrorsKeepThePluginText()
        {
            StringAssert.DoesNotContain("a rule that the game's owner", Describe(14000, "The requested mod was not found."));
        }

        private static string Describe(long errorRef, string serverMessage)
        {
            Type errorType = RequireType("Modio.ErrorEmbedded, Modio");
            Type codeType = RequireType("Modio.Errors.ErrorCode, Modio");
            object error = Activator.CreateInstance(
                errorType, AnyMember, null, new[] { Enum.ToObject(codeType, errorRef) }, null);
            errorType.GetField("Message").SetValue(error, serverMessage);

            MethodInfo describe = RequireType(
                    "CarX.Modding.Creator.Publishing.ModIo.ModIoPublisher, CarX.Modding.Creator.Publishing.ModIo")
                .GetMethod("Describe", AnyMember, null, new[] { errorType.BaseType }, null);

            return (string)describe.Invoke(null, new[] { error });
        }

        private static Type RequireType(string name)
        {
            Type type = Type.GetType(name);

            if (type == null)
            {
                Assert.Ignore($"{name} is not in the project.");
            }

            return type;
        }
    }
}
