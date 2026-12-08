using System;
using System.Collections.Generic;

namespace Game.Bots
{
    /// <summary>
    /// Decides whether this process runs a bot, starts a host on its own, or does nothing.
    /// Reads the Multiplayer Play Mode tag of the current player first, then the command line.
    /// </summary>
    public readonly struct BotLaunchOptions
    {
        #region Constants

        public const string BotTag = "Bot";
        public const string BotTagPrefix = "Bot_";
        public const string AutoHostTag = "AutoHost";
        public const string BotArg = "-bot";
        public const string BotProfileArg = "-botProfile";
        public const string AutoHostArg = "-autoHost";

        public const string SourceNone = "none";
        public const string SourceTag = "mppm-tag";
        public const string SourceCommandLine = "command-line";

        private static readonly char[] k_TagSeparators = { ';', ',', ' ', '\t', '\r', '\n' };

        #endregion

        #region Fields & Properties

        /// <summary>True if this process should run a bot.</summary>
        public bool IsBot { get; }

        /// <summary>True if this process should start a host on its own (and run no bot).</summary>
        public bool IsAutoHost { get; }

        /// <summary>The bot profile. Duel when not given or unknown.</summary>
        public BotProfile Profile { get; }

        /// <summary>True if a profile name was given but did not match any <see cref="BotProfile"/>.</summary>
        public bool HasUnknownProfile { get; }

        /// <summary>Where the options came from: none, mppm-tag or command-line.</summary>
        public string Source { get; }

        /// <summary>Options for a normal player: no bot, no auto host.</summary>
        public static BotLaunchOptions None => new BotLaunchOptions(false, false, BotProfile.Duel, false, SourceNone);

        #endregion

        #region Constructors

        public BotLaunchOptions(bool isBot, bool isAutoHost, BotProfile profile, bool hasUnknownProfile, string source)
        {
            IsBot = isBot;
            IsAutoHost = isAutoHost;
            Profile = profile;
            HasUnknownProfile = hasUnknownProfile;
            Source = source;
        }

        #endregion

        #region Public Methods

        /// <summary>
        /// Reads the options of the running process: the MPPM tag (Editor only) and the command line.
        /// </summary>
        public static BotLaunchOptions FromEnvironment()
        {
            string tags = string.Empty;
#if UNITY_EDITOR
            // The return type of ReadOnlyTags is not pinned down: NormalizeTags has overloads for both shapes.
            tags = NormalizeTags(Unity.Multiplayer.PlayMode.CurrentPlayer.ReadOnlyTags());
#endif
            return Parse(tags, Environment.GetCommandLineArgs());
        }

        /// <summary>Turns a single tag string into the tag list format used by <see cref="Parse"/>.</summary>
        public static string NormalizeTags(string tags) => tags ?? string.Empty;

        /// <summary>Turns a tag collection into the tag list format used by <see cref="Parse"/>.</summary>
        public static string NormalizeTags(IEnumerable<string> tags) => tags == null ? string.Empty : string.Join(";", tags);

        /// <summary>
        /// Parses MPPM tags and command line arguments. Tags win over the command line.
        /// </summary>
        /// <param name="tags">Tags separated by ';', ',' or whitespace. May be null.</param>
        /// <param name="args">Command line arguments. May be null.</param>
        public static BotLaunchOptions Parse(string tags, string[] args)
        {
            if (!string.IsNullOrEmpty(tags))
            {
                foreach (string tag in tags.Split(k_TagSeparators, StringSplitOptions.RemoveEmptyEntries))
                {
                    if (tag.Equals(AutoHostTag, StringComparison.OrdinalIgnoreCase))
                    {
                        return new BotLaunchOptions(false, true, BotProfile.Duel, false, SourceTag);
                    }

                    if (tag.Equals(BotTag, StringComparison.OrdinalIgnoreCase))
                    {
                        return new BotLaunchOptions(true, false, BotProfile.Duel, false, SourceTag);
                    }

                    if (tag.StartsWith(BotTagPrefix, StringComparison.OrdinalIgnoreCase))
                    {
                        bool known = TryParseProfile(tag.Substring(BotTagPrefix.Length), out BotProfile profile);
                        return new BotLaunchOptions(true, false, profile, !known, SourceTag);
                    }
                }
            }

            if (args == null)
            {
                return None;
            }

            bool isBot = false;
            bool isAutoHost = false;
            bool hasUnknownProfile = false;
            BotProfile argProfile = BotProfile.Duel;
            string profilePrefix = BotProfileArg + "=";

            for (int i = 0; i < args.Length; i++)
            {
                string arg = args[i];
                if (string.IsNullOrEmpty(arg)) continue;

                if (arg.Equals(BotArg, StringComparison.OrdinalIgnoreCase))
                {
                    isBot = true;
                }
                else if (arg.Equals(AutoHostArg, StringComparison.OrdinalIgnoreCase))
                {
                    isAutoHost = true;
                }
                else if (arg.StartsWith(profilePrefix, StringComparison.OrdinalIgnoreCase))
                {
                    isBot = true;
                    hasUnknownProfile = !TryParseProfile(arg.Substring(profilePrefix.Length), out argProfile);
                }
                else if (arg.Equals(BotProfileArg, StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
                {
                    isBot = true;
                    hasUnknownProfile = !TryParseProfile(args[i + 1], out argProfile);
                    i++;
                }
            }

            if (isBot)
            {
                return new BotLaunchOptions(true, false, argProfile, hasUnknownProfile, SourceCommandLine);
            }

            if (isAutoHost)
            {
                return new BotLaunchOptions(false, true, BotProfile.Duel, false, SourceCommandLine);
            }

            return None;
        }

        #endregion

        #region Private Methods

        private static bool TryParseProfile(string value, out BotProfile profile)
        {
            if (!string.IsNullOrWhiteSpace(value) &&
                Enum.TryParse(value.Trim(), true, out profile) &&
                Enum.IsDefined(typeof(BotProfile), profile))
            {
                return true;
            }

            profile = BotProfile.Duel;
            return false;
        }

        #endregion
    }
}
