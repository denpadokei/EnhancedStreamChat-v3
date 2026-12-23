#if CATCORE2
using CatCore.Models.Twitch.EventSub.Channel;
using CatCore.Models.Twitch.EventSub.ChannelPoints;
using CatCore.Models.Twitch.EventSub.Charity;
using CatCore.Models.Twitch.EventSub.Goal;
using CatCore.Models.Twitch.EventSub.HypeTrain;
using CatCore.Models.Twitch.EventSub.Moderation;
using System.Globalization;

namespace EnhancedStreamChat.Chat
{
    /// <summary>
    /// Builds the system message text shown in chat for the EventSub events added in CatCore 2.0 (alpha2+).
    /// </summary>
    internal static class EventSubMessageFormatter
    {
        public static string FormatHypeTrainBegin(HypeTrainEvent? data)
        {
            if (!data.HasValue) {
                return null;
            }
            var value = data.Value;
            return $"🚂 Hype Train started! (Level {value.Level})";
        }

        public static string FormatHypeTrainEnd(HypeTrainEvent? data)
        {
            if (!data.HasValue) {
                return null;
            }
            var value = data.Value;
            return $"🚂 Hype Train ended at Level {value.Level} (Total: {FormatNumber(value.Total)})";
        }

        public static string FormatGoalBegin(GoalEvent? data)
        {
            if (!data.HasValue) {
                return null;
            }
            var value = data.Value;
            return $"🎯 Goal started: {FormatGoal(value)}";
        }

        public static string FormatGoalEnd(GoalEvent? data)
        {
            if (!data.HasValue) {
                return null;
            }
            var value = data.Value;
            var result = value.IsAchieved == true ? "achieved" : "not achieved";
            return $"🎯 Goal ended: {FormatGoal(value)} ({result})";
        }

        public static string FormatCharityCampaignStarted(CharityCampaignEvent? data)
        {
            if (!data.HasValue) {
                return null;
            }
            var value = data.Value;
            return $"💖 Charity campaign started: {FormatCharity(value.CharityName)} ({FormatAmount(value.CurrentAmount)} / {FormatAmount(value.TargetAmount)})";
        }

        public static string FormatCharityCampaignStopped(CharityCampaignEvent? data)
        {
            if (!data.HasValue) {
                return null;
            }
            var value = data.Value;
            return $"💖 Charity campaign ended: {FormatCharity(value.CharityName)} ({FormatAmount(value.CurrentAmount)} raised)";
        }

        public static string FormatShoutoutReceived(ShoutoutReceivedEvent? data)
        {
            if (!data.HasValue) {
                return null;
            }
            var value = data.Value;
            var name = DisplayName(value.FromBroadcasterUserName, value.FromBroadcasterUserLogin);
            return value.ViewerCount > 0
                ? $"📣 {name} sent a shoutout! ({FormatNumber(value.ViewerCount)} viewers)"
                : $"📣 {name} sent a shoutout!";
        }

        public static string FormatUserBanned(BanEvent? data)
        {
            if (!data.HasValue) {
                return null;
            }
            var value = data.Value;
            var name = DisplayName(value.UserName, value.UserLogin);
            var moderator = DisplayName(value.ModeratorUserName, value.ModeratorUserLogin);
            var action = value.IsPermanent ? "banned" : "timed out";
            var message = $"🔨 {name} was {action} by {moderator}";
            return string.IsNullOrWhiteSpace(value.Reason) ? message : $"{message} (reason: {value.Reason})";
        }

        public static string FormatUserUnbanned(UnbanEvent? data)
        {
            if (!data.HasValue) {
                return null;
            }
            var value = data.Value;
            var name = DisplayName(value.UserName, value.UserLogin);
            var moderator = DisplayName(value.ModeratorUserName, value.ModeratorUserLogin);
            return $"🔓 {name} was unbanned by {moderator}";
        }

        public static string FormatAutomaticRewardRedeemed(AutomaticRewardRedemptionEvent? data)
        {
            if (!data.HasValue) {
                return null;
            }
            var value = data.Value;
            var name = DisplayName(value.UserName, value.UserLogin);
            // Reward is a value type in CatCore 2.0; its string and nullable members can still be null.
            var reward = value.Reward;
            var message = $"✨ {name} used {FormatRewardType(reward.Type)}";
            return reward.Emote is { } emote && !string.IsNullOrEmpty(emote.Name) ? $"{message} ({emote.Name})" : message;
        }

        public static string FormatCustomPowerUpRedeemed(CustomPowerUpRedemptionEvent? data)
        {
            if (!data.HasValue) {
                return null;
            }
            var value = data.Value;
            var name = DisplayName(value.UserName, value.UserLogin);
            // CustomPowerUp is a value type in CatCore 2.0; its string members can still be null.
            var powerUp = value.CustomPowerUp;
            var title = string.IsNullOrWhiteSpace(powerUp.Title) ? "a custom Power-up" : powerUp.Title;
            var message = $"⚡ {name} used {title} ({FormatNumber(powerUp.Bits)} bits)";
            return string.IsNullOrWhiteSpace(value.UserInput) ? message : $"{message}: {value.UserInput}";
        }

        private static string FormatGoal(GoalEvent data)
        {
            var description = string.IsNullOrWhiteSpace(data.Description)
                ? (string.IsNullOrEmpty(data.Type) ? "Goal" : data.Type.Replace('_', ' '))
                : data.Description;
            return $"{description} ({FormatNumber(data.CurrentAmount)}/{FormatNumber(data.TargetAmount)})";
        }

        private static string FormatCharity(string charityName)
        {
            return string.IsNullOrWhiteSpace(charityName) ? "Charity" : charityName;
        }

        private static string FormatRewardType(string type)
        {
            return type switch {
                "gigantify_an_emote" => "Gigantify an Emote",
                "message_effect" => "Message Effect",
                "celebration" => "On-Screen Celebration",
                _ => string.IsNullOrEmpty(type) ? "a Power-up" : type.Replace('_', ' '),
            };
        }

        private static string FormatAmount(CharityAmount? amount)
        {
            if (!amount.HasValue) {
                return "unknown";
            }
            var amountValue = amount.Value;
            var value = (decimal)amountValue.Value;
            for (var i = 0; i < amountValue.DecimalPlaces; i++) {
                value /= 10m;
            }
            var text = value.ToString("0.##", CultureInfo.InvariantCulture);
            return string.IsNullOrEmpty(amountValue.Currency) ? text : $"{text} {amountValue.Currency}";
        }

        private static string FormatNumber(int value)
        {
            return value.ToString("N0", CultureInfo.InvariantCulture);
        }

        private static string DisplayName(string name, string login)
        {
            if (!string.IsNullOrWhiteSpace(name)) {
                return name;
            }
            return string.IsNullOrWhiteSpace(login) ? "Unknown user" : login;
        }
    }
}
#endif
