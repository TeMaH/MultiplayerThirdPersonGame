using Game.Bots;
using NUnit.Framework;

namespace Game.Tests
{
    /// <summary>
    /// Tests for parsing MPPM tags and command line arguments into <see cref="BotLaunchOptions"/>.
    /// </summary>
    public class BotLaunchOptionsTests
    {
        [Test]
        public void EmptyTagsAndNullArgs_ReturnsNone()
        {
            var options = BotLaunchOptions.Parse("", null);

            Assert.That(options.IsBot, Is.False);
            Assert.That(options.IsAutoHost, Is.False);
            Assert.That(options.Source, Is.EqualTo("none"));
        }

        [Test]
        public void NullTagsAndEmptyArgs_ReturnsNone()
        {
            var options = BotLaunchOptions.Parse(null, new string[0]);

            Assert.That(options.IsBot, Is.False);
            Assert.That(options.IsAutoHost, Is.False);
        }

        [Test]
        public void BotTag_EnablesDuelFromTag()
        {
            var options = BotLaunchOptions.Parse("Bot", null);

            Assert.That(options.IsBot, Is.True);
            Assert.That(options.Profile, Is.EqualTo(BotProfile.Duel));
            Assert.That(options.HasUnknownProfile, Is.False);
            Assert.That(options.Source, Is.EqualTo("mppm-tag"));
        }

        [Test]
        public void BotPrefixTag_IsCaseInsensitive_SelectsStrafe()
        {
            var options = BotLaunchOptions.Parse("bot_strafe", null);

            Assert.That(options.IsBot, Is.True);
            Assert.That(options.Profile, Is.EqualTo(BotProfile.Strafe));
        }

        [Test]
        public void BotIdleTag_SelectsIdle()
        {
            var options = BotLaunchOptions.Parse("Bot_Idle", null);

            Assert.That(options.Profile, Is.EqualTo(BotProfile.Idle));
        }

        [Test]
        public void BotUnknownProfileTag_FallsBackToDuel_AndFlagsUnknown()
        {
            var options = BotLaunchOptions.Parse("Bot_Banana", null);

            Assert.That(options.IsBot, Is.True);
            Assert.That(options.Profile, Is.EqualTo(BotProfile.Duel));
            Assert.That(options.HasUnknownProfile, Is.True);
        }

        [Test]
        public void BotNumericProfileTag_IsTreatedAsUnknown()
        {
            var options = BotLaunchOptions.Parse("Bot_7", null);

            Assert.That(options.IsBot, Is.True);
            Assert.That(options.Profile, Is.EqualTo(BotProfile.Duel));
            Assert.That(options.HasUnknownProfile, Is.True);
        }

        [Test]
        public void AutoHostTag_EnablesAutoHostOnly()
        {
            var options = BotLaunchOptions.Parse("AutoHost", null);

            Assert.That(options.IsAutoHost, Is.True);
            Assert.That(options.IsBot, Is.False);
        }

        [Test]
        public void OtherTagsAmongBotTag_AreIgnored()
        {
            var options = BotLaunchOptions.Parse("Red;Bot_Wander", null);

            Assert.That(options.IsBot, Is.True);
            Assert.That(options.Profile, Is.EqualTo(BotProfile.Wander));
        }

        [Test]
        public void UnrelatedTag_DoesNotEnableBot()
        {
            var options = BotLaunchOptions.Parse("Robot", null);

            Assert.That(options.IsBot, Is.False);
        }

        [Test]
        public void BotArg_EnablesDuelFromCommandLine()
        {
            var options = BotLaunchOptions.Parse("", new[] { "Unity.exe", "-bot" });

            Assert.That(options.IsBot, Is.True);
            Assert.That(options.Profile, Is.EqualTo(BotProfile.Duel));
            Assert.That(options.Source, Is.EqualTo("command-line"));
        }

        [Test]
        public void BotProfileArgWithEquals_SelectsStrafe()
        {
            var options = BotLaunchOptions.Parse("", new[] { "Unity.exe", "-botProfile=Strafe" });

            Assert.That(options.IsBot, Is.True);
            Assert.That(options.Profile, Is.EqualTo(BotProfile.Strafe));
        }

        [Test]
        public void BotProfileArgWithSeparateValue_SelectsWander()
        {
            var options = BotLaunchOptions.Parse("", new[] { "Unity.exe", "-botProfile", "Wander" });

            Assert.That(options.IsBot, Is.True);
            Assert.That(options.Profile, Is.EqualTo(BotProfile.Wander));
        }

        [Test]
        public void AutoHostArg_EnablesAutoHostOnly()
        {
            var options = BotLaunchOptions.Parse("", new[] { "Unity.exe", "-autoHost" });

            Assert.That(options.IsAutoHost, Is.True);
            Assert.That(options.IsBot, Is.False);
        }

        [Test]
        public void BotArgWinsOverAutoHostArg()
        {
            var options = BotLaunchOptions.Parse("", new[] { "Unity.exe", "-autoHost", "-bot" });

            Assert.That(options.IsBot, Is.True);
            Assert.That(options.IsAutoHost, Is.False);
        }

        [Test]
        public void TagWinsOverCommandLine()
        {
            var options = BotLaunchOptions.Parse("Bot_Idle", new[] { "Unity.exe", "-botProfile=Strafe" });

            Assert.That(options.Profile, Is.EqualTo(BotProfile.Idle));
        }

        [Test]
        public void NormalizeTags_NullString_ReturnsEmpty()
        {
            Assert.That(BotLaunchOptions.NormalizeTags((string)null), Is.EqualTo(""));
        }

        [Test]
        public void NormalizeTags_Collection_JoinsWithSemicolon()
        {
            Assert.That(BotLaunchOptions.NormalizeTags(new[] { "A", "B" }), Is.EqualTo("A;B"));
        }
    }
}
