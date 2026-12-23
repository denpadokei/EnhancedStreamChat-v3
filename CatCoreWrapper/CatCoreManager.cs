using CatCore;
using CatCore.Logging;
using CatCore.Models.Shared;
#if CATCORE2
using CatCore.Models.Twitch.EventSub.Channel;
using CatCore.Models.Twitch.EventSub.ChannelPoints;
using CatCore.Models.Twitch.EventSub.Charity;
using CatCore.Models.Twitch.EventSub.Goal;
using CatCore.Models.Twitch.EventSub.HypeTrain;
using CatCore.Models.Twitch.EventSub.Moderation;
#endif
using CatCore.Models.Twitch.Helix.Responses.Badges;
using CatCore.Models.Twitch.IRC;
using CatCore.Models.Twitch.Media;
using CatCore.Models.Twitch.PubSub.Responses;
using CatCore.Models.Twitch.PubSub.Responses.ChannelPointsChannelV1;
using CatCore.Services.Multiplexer;
using CatCore.Services.Twitch;
using CatCore.Services.Twitch.Interfaces;
using EnhancedStreamChat.Interfaces;
using IPA.Logging;
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;
using Zenject;

namespace EnhancedStreamChat.CatCoreWrapper
{
    internal class CatCoreManager : IDisposable, ICatCoreManager, IInitializable
    {
        //ﾟ+｡*ﾟ+｡｡+ﾟ*｡+ﾟ ﾟ+｡*ﾟ+｡｡+ﾟ*｡+ﾟ ﾟ+｡*ﾟ+｡*ﾟ+｡｡+ﾟ*｡+ﾟ ﾟ+｡*ﾟ+｡｡+ﾟ*｡+ﾟ ﾟ+｡*ﾟ+｡*ﾟ+｡｡+ﾟ*｡+ﾟ ﾟ+｡*ﾟ+｡｡+ﾟ*｡+ﾟ ﾟ+｡*
        #region // プロパティ
        #endregion
        //ﾟ+｡*ﾟ+｡｡+ﾟ*｡+ﾟ ﾟ+｡*ﾟ+｡｡+ﾟ*｡+ﾟ ﾟ+｡*ﾟ+｡*ﾟ+｡｡+ﾟ*｡+ﾟ ﾟ+｡*ﾟ+｡｡+ﾟ*｡+ﾟ ﾟ+｡*ﾟ+｡*ﾟ+｡｡+ﾟ*｡+ﾟ ﾟ+｡*ﾟ+｡｡+ﾟ*｡+ﾟ ﾟ+｡*
        #region // イベント
        public event Action<MultiplexedPlatformService> OnAuthenticatedStateChanged;
        public event Action<MultiplexedPlatformService> OnChatConnected;
        public event Action<MultiplexedPlatformService, MultiplexedMessage> OnTextMessageReceived;
        public event Action<ITwitchService, TwitchMessage> OnTwitchTextMessageReceived;
        public event Action<MultiplexedPlatformService, MultiplexedChannel> OnJoinChannel;
        public event Action<MultiplexedPlatformService, MultiplexedChannel> OnLeaveChannel;
        public event Action<MultiplexedPlatformService, MultiplexedChannel> OnRoomStateUpdated;
        public event Action<MultiplexedPlatformService, MultiplexedChannel, string> OnMessageDeleted;
        public event Action<MultiplexedPlatformService, MultiplexedChannel, string> OnChatCleared;
        public event OnRewardRedeemedHandler OnRewardRedeemed;
        public event OnFollowHandler OnFollow;
#if CATCORE2
        public event Action<string, HypeTrainEvent> OnHypeTrainBegin;
        public event Action<string, HypeTrainEvent> OnHypeTrainEnd;
        public event Action<string, GoalEvent> OnGoalBegin;
        public event Action<string, GoalEvent> OnGoalEnd;
        public event Action<string, CharityCampaignEvent> OnCharityCampaignStarted;
        public event Action<string, CharityCampaignEvent> OnCharityCampaignStopped;
        public event Action<string, ShoutoutReceivedEvent> OnShoutoutReceived;
        public event Action<string, BanEvent> OnUserBanned;
        public event Action<string, UnbanEvent> OnUserUnbanned;
        public event Action<string, AutomaticRewardRedemptionEvent> OnAutomaticRewardRedeemed;
        public event Action<string, CustomPowerUpRedemptionEvent> OnCustomPowerUpRedeemed;
#endif
        #endregion
        //ﾟ+｡*ﾟ+｡｡+ﾟ*｡+ﾟ ﾟ+｡*ﾟ+｡｡+ﾟ*｡+ﾟ ﾟ+｡*ﾟ+｡*ﾟ+｡｡+ﾟ*｡+ﾟ ﾟ+｡*ﾟ+｡｡+ﾟ*｡+ﾟ ﾟ+｡*ﾟ+｡*ﾟ+｡｡+ﾟ*｡+ﾟ ﾟ+｡*ﾟ+｡｡+ﾟ*｡+ﾟ ﾟ+｡*
        #region // コマンド用メソッド
        #endregion
        //ﾟ+｡*ﾟ+｡｡+ﾟ*｡+ﾟ ﾟ+｡*ﾟ+｡｡+ﾟ*｡+ﾟ ﾟ+｡*ﾟ+｡*ﾟ+｡｡+ﾟ*｡+ﾟ ﾟ+｡*ﾟ+｡｡+ﾟ*｡+ﾟ ﾟ+｡*ﾟ+｡*ﾟ+｡｡+ﾟ*｡+ﾟ ﾟ+｡*ﾟ+｡｡+ﾟ*｡+ﾟ ﾟ+｡*
        #region // オーバーライドメソッド
        #endregion
        //ﾟ+｡*ﾟ+｡｡+ﾟ*｡+ﾟ ﾟ+｡*ﾟ+｡｡+ﾟ*｡+ﾟ ﾟ+｡*ﾟ+｡*ﾟ+｡｡+ﾟ*｡+ﾟ ﾟ+｡*ﾟ+｡｡+ﾟ*｡+ﾟ ﾟ+｡*ﾟ+｡*ﾟ+｡｡+ﾟ*｡+ﾟ ﾟ+｡*ﾟ+｡｡+ﾟ*｡+ﾟ ﾟ+｡*
        #region // パブリックメソッド
        public void Initialize()
        {
            this.RunService();
        }
        public void RunService()
        {
            if (this._instance == null) {
                return;
            }
            this._chatServiceMultiplexer = this._instance.RunAllServices();
            this._twitchPratformService = this._chatServiceMultiplexer.GetTwitchPlatformService();
            this._twitchIrcService = typeof(TwitchService).GetField("_twitchIrcService", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(this._twitchPratformService);
            this._ircstart = ResolveIrcMethod(this._twitchIrcService, "CatCore.Services.Twitch.Interfaces.ITwitchIrcService.Start", "Start");
            this._ircstop = ResolveIrcMethod(this._twitchIrcService, "CatCore.Services.Twitch.Interfaces.ITwitchIrcService.Stop", "Stop");
#pragma warning disable CS0618 // Legacy PubSub is still the only source of follow and custom reward redemption events.
            this._twitchPubSubServiceManager = this._twitchPratformService.GetPubSubService();
            this._twitchPubSubServiceManager.OnFollow += this.OnTwitchPubSubServiceManager_OnFollow;
            this._twitchPubSubServiceManager.OnRewardRedeemed += this.OnTwitchPubSubServiceManager_OnRewardRedeemed;
#pragma warning restore CS0618
#if CATCORE2
            this._twitchEventSubService = this._twitchPratformService.GetEventSubService();
            if (this._twitchEventSubService != null) {
                this._twitchEventSubService.HypeTrain.OnBegin += this.EventSubHypeTrainOnBegin;
                this._twitchEventSubService.HypeTrain.OnEnd += this.EventSubHypeTrainOnEnd;
                this._twitchEventSubService.Goal.OnBegin += this.EventSubGoalOnBegin;
                this._twitchEventSubService.Goal.OnEnd += this.EventSubGoalOnEnd;
                this._twitchEventSubService.Charity.OnStarted += this.EventSubCharityOnStarted;
                this._twitchEventSubService.Charity.OnStopped += this.EventSubCharityOnStopped;
                this._twitchEventSubService.ChannelActivity.OnShoutoutReceived += this.EventSubChannelActivityOnShoutoutReceived;
                this._twitchEventSubService.Moderation.OnBanned += this.EventSubModerationOnBanned;
                this._twitchEventSubService.Moderation.OnUnbanned += this.EventSubModerationOnUnbanned;
                this._twitchEventSubService.ChannelPoints.OnAutomaticRewardRedeemed += this.EventSubChannelPointsOnAutomaticRewardRedeemed;
                this._twitchEventSubService.ChannelActivity.OnCustomPowerUpRedeemed += this.EventSubChannelActivityOnCustomPowerUpRedeemed;
            }
#endif
            this._chatServiceMultiplexer.OnAuthenticatedStateChanged += this.ChatServiceMultiplexerOnAuthenticatedStateChanged;
            this._chatServiceMultiplexer.OnChatConnected += this.ChatServiceMultiplexerOnChatConnected;
            this._chatServiceMultiplexer.OnTextMessageReceived += this.ChatServiceMultiplexerOnTextMessageReceived;
            this._twitchPratformService.OnTextMessageReceived += this.OnTwitchPratformService_OnTextMessageReceived;
            this._chatServiceMultiplexer.OnJoinChannel += this.ChatServiceMultiplexerOnJoinChannel;
            this._chatServiceMultiplexer.OnLeaveChannel += this.ChatServiceMultiplexerOnLeaveChannel;
            this._chatServiceMultiplexer.OnRoomStateUpdated += this.ChatServiceMultiplexer_OnRoomStateUpdated;
            this._chatServiceMultiplexer.OnMessageDeleted += this.ChatServiceMultiplexer_OnMessageDeleted;
            this._chatServiceMultiplexer.OnChatCleared += this.ChatServiceMultiplexer_OnChatCleared;
        }

        public void LaunchWebPortal(bool shouldLaunchPortal = true)
        {
            if (!shouldLaunchPortal) {
                return;
            }
            this._instance.LaunchWebPortal();
        }

        public Task IrcStart()
        {
            if (this._twitchIrcService == null || this._ircstart == null) {
                return Task.CompletedTask;
            }
            var task = this._ircstart.Invoke(this._twitchIrcService, null);
            return task as Task ?? Task.CompletedTask;
        }

        public Task IrcStop()
        {
            if (this._twitchIrcService == null || this._ircstop == null) {
                return Task.CompletedTask;
            }
            var task = this._ircstop.Invoke(this._twitchIrcService, null);
            return task as Task ?? Task.CompletedTask;
        }

        private static MethodInfo ResolveIrcMethod(object instance, string explicitName, string fallbackName)
        {
            var type = instance?.GetType();
            if (type == null) {
                return null;
            }
            return type.GetMethod(explicitName, BindingFlags.NonPublic | BindingFlags.Instance)
                ?? type.GetMethod(fallbackName, BindingFlags.Public | BindingFlags.Instance, null, Type.EmptyTypes, null);
        }

        public Task PubSubStart(object instance)
        {
            var method = ResolvePubSubMethod(instance, "CatCore.Services.Twitch.TwitchPubSubServiceExperimentalAgent.Start", "Start", typeof(bool));
            if (method == null) {
                return Task.CompletedTask;
            }
            var task = method.Invoke(instance, new object[] { false });
            return task as Task ?? Task.CompletedTask;
        }

        public Task PubSubStop(object instance)
        {
            var method = ResolvePubSubMethod(instance, "CatCore.Services.Twitch.TwitchPubSubServiceExperimentalAgent.Stop", "Stop", typeof(string));
            if (method == null) {
                return Task.CompletedTask;
            }
            var task = method.Invoke(instance, new object[] { "Forced to go close" });
            return task as Task ?? Task.CompletedTask;
        }

        private static MethodInfo ResolvePubSubMethod(object instance, string explicitName, string fallbackName, Type parameterType)
        {
            var type = instance?.GetType();
            if (type == null) {
                return null;
            }
            return type.GetMethod(explicitName, BindingFlags.NonPublic | BindingFlags.Instance)
                ?? type.GetMethod(fallbackName, BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance, null, new Type[] { parameterType }, null);
        }

        /// <summary>
        /// Retrieves the badges that can be displayed in the given channel, including global badges.
        /// Used to resolve the badges of a message relayed through Twitch Shared Chat.
        /// </summary>
        public async Task<IReadOnlyDictionary<string, IChatBadge>> GetChatBadgesAsync(string channelId)
        {
            if (string.IsNullOrEmpty(channelId)) {
                return null;
            }
            if (!IsValidTwitchChannelId(channelId)) {
                Logger.Warn($"Cannot retrieve chat badges for invalid Twitch channel id \"{channelId}\".");
                return null;
            }
            if (this._twitchPratformService == null) {
                return null;
            }
            Task<IReadOnlyDictionary<string, IChatBadge>> globalBadgesTask = null;
            try {
                var helixApiService = this._twitchPratformService.GetHelixApiService();
                lock (this._globalBadgesLock) {
                    // Never keep a faulted or canceled request cached; concurrent callers share a healthy in-flight request.
                    if (this._globalBadgesTask == null || this._globalBadgesTask.IsFaulted || this._globalBadgesTask.IsCanceled) {
                        this._globalBadgesTask = this.FetchGlobalBadgesAsync(helixApiService);
                    }
                    globalBadgesTask = this._globalBadgesTask;
                }
                var channelBadgesTask = this.FetchChannelBadgesAsync(helixApiService, channelId);
                IReadOnlyDictionary<string, IChatBadge> globalBadges = null;
                IReadOnlyDictionary<string, IChatBadge> channelBadges = null;
                Exception globalException = null;
                Exception channelException = null;
                try {
                    globalBadges = await globalBadgesTask.ConfigureAwait(false);
                }
                catch (Exception e) {
                    globalException = e;
                }
                try {
                    channelBadges = await channelBadgesTask.ConfigureAwait(false);
                }
                catch (Exception e) {
                    channelException = e;
                }
                if (globalException != null) {
                    this.ResetGlobalBadgesTask(globalBadgesTask);
                    Logger.Error($"Failed to retrieve the global Twitch chat badges for channel {channelId}. {globalException}");
                }
                if (channelException != null) {
                    Logger.Error($"Failed to retrieve the Twitch chat badges for channel {channelId}. {channelException}");
                }
                if (globalException != null || channelException != null) {
                    return null;
                }
                if (globalBadges == null) {
                    // Do not cache a failed request, so that it can be retried by the next message.
                    this.ResetGlobalBadgesTask(globalBadgesTask);
                    Logger.Warn($"Failed to retrieve the global Twitch chat badges for channel {channelId}: the global badges response had no data.");
                    return null;
                }
                if (channelBadges == null) {
                    Logger.Warn($"Failed to retrieve the channel Twitch chat badges for channel {channelId}: the channel badges response had no data.");
                    return null;
                }
                var badges = new Dictionary<string, IChatBadge>(StringComparer.Ordinal);
                foreach (var badge in globalBadges) {
                    badges[badge.Key] = badge.Value;
                }
                foreach (var badge in channelBadges) {
                    badges[badge.Key] = badge.Value;
                }
                return badges;
            }
            catch (Exception e) {
                if (globalBadgesTask != null) {
                    this.ResetGlobalBadgesTask(globalBadgesTask);
                }
                Logger.Error($"Failed to retrieve chat badges for channel {channelId}. {e}");
                return null;
            }
        }

        /// <summary>
        /// Resolves a channel id to its display name, e.g. for the source channel of a Shared Chat message.
        /// </summary>
        public async Task<string> GetChannelDisplayNameAsync(string channelId)
        {
            if (string.IsNullOrEmpty(channelId)) {
                return null;
            }
            if (!IsValidTwitchChannelId(channelId)) {
                Logger.Warn($"Cannot resolve the display name for invalid Twitch channel id \"{channelId}\".");
                return null;
            }
            if (this._twitchPratformService == null) {
                return null;
            }
            try {
                var response = await this._twitchPratformService.GetHelixApiService()
                    .FetchUserInfo(userIds: new[] { channelId })
                    .ConfigureAwait(false);
                if (response.HasValue) {
                    var users = response.Value.Data;
                    if (users != null && users.Count > 0) {
                        var user = users[0];
                        return user.DisplayName ?? user.LoginName;
                    }
                }
            }
            catch (Exception e) {
                Logger.Error($"Failed to resolve the display name of channel {channelId}. {e}");
            }
            return null;
        }
        #endregion
        //ﾟ+｡*ﾟ+｡｡+ﾟ*｡+ﾟ ﾟ+｡*ﾟ+｡｡+ﾟ*｡+ﾟ ﾟ+｡*ﾟ+｡*ﾟ+｡｡+ﾟ*｡+ﾟ ﾟ+｡*ﾟ+｡｡+ﾟ*｡+ﾟ ﾟ+｡*ﾟ+｡*ﾟ+｡｡+ﾟ*｡+ﾟ ﾟ+｡*ﾟ+｡｡+ﾟ*｡+ﾟ ﾟ+｡*
        #region // プライベートメソッド
        private void ChatServiceMultiplexerOnTextMessageReceived(MultiplexedPlatformService arg1, MultiplexedMessage arg2)
        {
            this.OnTextMessageReceived?.Invoke(arg1, arg2);
        }
        private void OnTwitchPratformService_OnTextMessageReceived(ITwitchService arg1, TwitchMessage arg2)
        {
            this.OnTwitchTextMessageReceived?.Invoke(arg1, arg2);
        }

        private void ChatServiceMultiplexerOnChatConnected(MultiplexedPlatformService obj)
        {
            this.OnChatConnected?.Invoke(obj);
        }

        private void ChatServiceMultiplexerOnJoinChannel(MultiplexedPlatformService arg1, MultiplexedChannel arg2)
        {
            this.OnJoinChannel?.Invoke(arg1, arg2);
        }
        private void ChatServiceMultiplexer_OnChatCleared(MultiplexedPlatformService arg1, MultiplexedChannel arg2, string arg3)
        {
            this.OnChatCleared?.Invoke(arg1, arg2, arg3);
        }

        private void ChatServiceMultiplexer_OnMessageDeleted(MultiplexedPlatformService arg1, MultiplexedChannel arg2, string arg3)
        {
            this.OnMessageDeleted?.Invoke(arg1, arg2, arg3);
        }

        private void ChatServiceMultiplexer_OnRoomStateUpdated(MultiplexedPlatformService arg1, MultiplexedChannel arg2)
        {
            this.OnRoomStateUpdated?.Invoke(arg1, arg2);
        }

        private void ChatServiceMultiplexerOnLeaveChannel(MultiplexedPlatformService arg1, MultiplexedChannel arg2)
        {
            this.OnLeaveChannel?.Invoke(arg1, arg2);
        }

        private void ChatServiceMultiplexerOnAuthenticatedStateChanged(MultiplexedPlatformService obj)
        {
            this.OnAuthenticatedStateChanged?.Invoke(obj);
        }

        private void OnTwitchPubSubServiceManager_OnRewardRedeemed(string arg1, RewardRedeemedData arg2)
        {
            this.OnRewardRedeemed?.Invoke(arg1, arg2);
        }

        private void OnTwitchPubSubServiceManager_OnFollow(string arg1, Follow arg2)
        {
            this.OnFollow?.Invoke(arg1, arg2);
        }

#if CATCORE2
        private void EventSubHypeTrainOnBegin(string channelId, HypeTrainEvent data)
        {
            this.OnHypeTrainBegin?.Invoke(channelId, data);
        }

        private void EventSubHypeTrainOnEnd(string channelId, HypeTrainEvent data)
        {
            this.OnHypeTrainEnd?.Invoke(channelId, data);
        }

        private void EventSubGoalOnBegin(string channelId, GoalEvent data)
        {
            this.OnGoalBegin?.Invoke(channelId, data);
        }

        private void EventSubGoalOnEnd(string channelId, GoalEvent data)
        {
            this.OnGoalEnd?.Invoke(channelId, data);
        }

        private void EventSubCharityOnStarted(string channelId, CharityCampaignEvent data)
        {
            this.OnCharityCampaignStarted?.Invoke(channelId, data);
        }

        private void EventSubCharityOnStopped(string channelId, CharityCampaignEvent data)
        {
            this.OnCharityCampaignStopped?.Invoke(channelId, data);
        }

        private void EventSubChannelActivityOnShoutoutReceived(string channelId, ShoutoutReceivedEvent data)
        {
            this.OnShoutoutReceived?.Invoke(channelId, data);
        }

        private void EventSubModerationOnBanned(string channelId, BanEvent data)
        {
            this.OnUserBanned?.Invoke(channelId, data);
        }

        private void EventSubModerationOnUnbanned(string channelId, UnbanEvent data)
        {
            this.OnUserUnbanned?.Invoke(channelId, data);
        }

        private void EventSubChannelPointsOnAutomaticRewardRedeemed(string channelId, AutomaticRewardRedemptionEvent data)
        {
            this.OnAutomaticRewardRedeemed?.Invoke(channelId, data);
        }

        private void EventSubChannelActivityOnCustomPowerUpRedeemed(string channelId, CustomPowerUpRedemptionEvent data)
        {
            this.OnCustomPowerUpRedeemed?.Invoke(channelId, data);
        }
#endif

        private async Task<IReadOnlyDictionary<string, IChatBadge>> FetchGlobalBadgesAsync(ITwitchHelixApiService helixApiService)
        {
            var response = await helixApiService.GetGlobalBadges().ConfigureAwait(false);
            if (!response.HasValue) {
                return null;
            }
            var value = response.Value;
            if (value.Data == null) {
                return null;
            }
            return ParseBadges("TwitchGlobalBadge_", value.Data);
        }

        private async Task<IReadOnlyDictionary<string, IChatBadge>> FetchChannelBadgesAsync(ITwitchHelixApiService helixApiService, string channelId)
        {
            var response = await helixApiService.GetBadgesForChannel(channelId).ConfigureAwait(false);
            if (!response.HasValue) {
                return null;
            }
            var value = response.Value;
            if (value.Data == null) {
                return null;
            }
            return ParseBadges($"TwitchChannelBadge_{channelId}", value.Data);
        }

        private void ResetGlobalBadgesTask(Task<IReadOnlyDictionary<string, IChatBadge>> task)
        {
            if (task == null) {
                return;
            }
            lock (this._globalBadgesLock) {
                if (ReferenceEquals(this._globalBadgesTask, task)) {
                    this._globalBadgesTask = null;
                }
            }
        }

        private static bool IsValidTwitchChannelId(string channelId)
        {
            if (string.IsNullOrEmpty(channelId)) {
                return false;
            }
            for (var i = 0; i < channelId.Length; i++) {
                if (channelId[i] < '0' || channelId[i] > '9') {
                    return false;
                }
            }
            return true;
        }

        private static bool IsValidBadgeImageUrl(string url)
        {
            return !string.IsNullOrWhiteSpace(url)
                && Uri.TryCreate(url, UriKind.Absolute, out var uri)
                && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
        }

        private static IReadOnlyDictionary<string, IChatBadge> ParseBadges(string idPrefix, IReadOnlyList<BadgeData> badgeData)
        {
            var badges = new Dictionary<string, IChatBadge>(StringComparer.Ordinal);
            if (badgeData == null) {
                return badges;
            }
            foreach (var badge in badgeData) {
                if (badge.Versions == null) {
                    continue;
                }
                foreach (var version in badge.Versions) {
                    var imageUrl = version.ImageUrl4X;
                    if (!IsValidBadgeImageUrl(imageUrl)) {
                        Logger.Warn($"Skipping Twitch badge \"{badge.SetId}/{version.Id}\" because its image URL is not a valid absolute http(s) URI.");
                        continue;
                    }
                    var identifier = $"{badge.SetId}/{version.Id}";
                    badges[identifier] = new TwitchBadge(idPrefix + identifier, badge.SetId, imageUrl);
                }
            }
            return badges;
        }

        private void CatCoreLogHandler(CustomLogLevel logLevel, string context, string message)
        {
            Logger.Log.GetChildLogger("CatCore").Log(
                logLevel switch
                {
                    CustomLogLevel.Trace => IPA.Logging.Logger.Level.Trace,
                    CustomLogLevel.Debug => IPA.Logging.Logger.Level.Debug,
                    CustomLogLevel.Information => IPA.Logging.Logger.Level.Info,
                    CustomLogLevel.Warning => IPA.Logging.Logger.Level.Warning,
                    CustomLogLevel.Error => IPA.Logging.Logger.Level.Error,
                    CustomLogLevel.Critical => IPA.Logging.Logger.Level.Critical,
                    _ => IPA.Logging.Logger.Level.Debug
                },
                $"{context} | {message}");
        }
        #endregion
        //ﾟ+｡*ﾟ+｡｡+ﾟ*｡+ﾟ ﾟ+｡*ﾟ+｡｡+ﾟ*｡+ﾟ ﾟ+｡*ﾟ+｡*ﾟ+｡｡+ﾟ*｡+ﾟ ﾟ+｡*ﾟ+｡｡+ﾟ*｡+ﾟ ﾟ+｡*ﾟ+｡*ﾟ+｡｡+ﾟ*｡+ﾟ ﾟ+｡*ﾟ+｡｡+ﾟ*｡+ﾟ ﾟ+｡*
        #region // メンバ変数
        private readonly CatCoreInstance _instance;
        private ChatServiceMultiplexer _chatServiceMultiplexer;
        private ITwitchService _twitchPratformService;
        private ITwitchPubSubServiceManager _twitchPubSubServiceManager;
#if CATCORE2
        private ITwitchEventSubService _twitchEventSubService;
#endif
        private readonly object _globalBadgesLock = new object();
        private Task<IReadOnlyDictionary<string, IChatBadge>> _globalBadgesTask;
        private bool _disposedValue;
        private object _twitchIrcService;
        private MethodInfo _ircstart;
        private MethodInfo _ircstop;
        #endregion
        //ﾟ+｡*ﾟ+｡｡+ﾟ*｡+ﾟ ﾟ+｡*ﾟ+｡｡+ﾟ*｡+ﾟ ﾟ+｡*ﾟ+｡*ﾟ+｡｡+ﾟ*｡+ﾟ ﾟ+｡*ﾟ+｡｡+ﾟ*｡+ﾟ ﾟ+｡*ﾟ+｡*ﾟ+｡｡+ﾟ*｡+ﾟ ﾟ+｡*ﾟ+｡｡+ﾟ*｡+ﾟ ﾟ+｡*
        #region // 構築・破棄
        public CatCoreManager()
        {
            this._instance = CatCoreInstance.Create(this.CatCoreLogHandler);
        }

        protected virtual void Dispose(bool disposing)
        {
            if (!this._disposedValue) {
                if (disposing) {
                    this._instance.OnLogReceived -= this.CatCoreLogHandler;
                    this._chatServiceMultiplexer.OnAuthenticatedStateChanged -= this.ChatServiceMultiplexerOnAuthenticatedStateChanged;
                    this._chatServiceMultiplexer.OnChatConnected -= this.ChatServiceMultiplexerOnChatConnected;
                    this._chatServiceMultiplexer.OnTextMessageReceived -= this.ChatServiceMultiplexerOnTextMessageReceived;
                    this._chatServiceMultiplexer.OnJoinChannel -= this.ChatServiceMultiplexerOnJoinChannel;
                    this._chatServiceMultiplexer.OnLeaveChannel -= this.ChatServiceMultiplexerOnLeaveChannel;
                    this._chatServiceMultiplexer.OnRoomStateUpdated -= this.ChatServiceMultiplexer_OnRoomStateUpdated;
                    this._chatServiceMultiplexer.OnMessageDeleted -= this.ChatServiceMultiplexer_OnMessageDeleted;
                    this._chatServiceMultiplexer.OnChatCleared -= this.ChatServiceMultiplexer_OnChatCleared;

#pragma warning disable CS0618 // Legacy PubSub is still the only source of follow and custom reward redemption events.
                    this._twitchPubSubServiceManager.OnFollow -= this.OnTwitchPubSubServiceManager_OnFollow;
                    this._twitchPubSubServiceManager.OnRewardRedeemed -= this.OnTwitchPubSubServiceManager_OnRewardRedeemed;
#pragma warning restore CS0618

#if CATCORE2
                    try {
                        if (this._twitchEventSubService != null) {
                            this._twitchEventSubService.HypeTrain.OnBegin -= this.EventSubHypeTrainOnBegin;
                            this._twitchEventSubService.HypeTrain.OnEnd -= this.EventSubHypeTrainOnEnd;
                            this._twitchEventSubService.Goal.OnBegin -= this.EventSubGoalOnBegin;
                            this._twitchEventSubService.Goal.OnEnd -= this.EventSubGoalOnEnd;
                            this._twitchEventSubService.Charity.OnStarted -= this.EventSubCharityOnStarted;
                            this._twitchEventSubService.Charity.OnStopped -= this.EventSubCharityOnStopped;
                            this._twitchEventSubService.ChannelActivity.OnShoutoutReceived -= this.EventSubChannelActivityOnShoutoutReceived;
                            this._twitchEventSubService.Moderation.OnBanned -= this.EventSubModerationOnBanned;
                            this._twitchEventSubService.Moderation.OnUnbanned -= this.EventSubModerationOnUnbanned;
                            this._twitchEventSubService.ChannelPoints.OnAutomaticRewardRedeemed -= this.EventSubChannelPointsOnAutomaticRewardRedeemed;
                            this._twitchEventSubService.ChannelActivity.OnCustomPowerUpRedeemed -= this.EventSubChannelActivityOnCustomPowerUpRedeemed;
                        }
                    }
                    catch (Exception e) {
                        Logger.Warn($"Failed to unsubscribe from CatCore EventSub events during dispose; continuing cleanup. {e}");
                    }
#endif

                    this._twitchPratformService.OnTextMessageReceived -= this.OnTwitchPratformService_OnTextMessageReceived;
                }
                this._disposedValue = true;
            }
        }

        public void Dispose()
        {
            // このコードを変更しないでください。クリーンアップ コードを 'Dispose(bool disposing)' メソッドに記述します
            this.Dispose(disposing: true);
            GC.SuppressFinalize(this);
        }
        #endregion
    }
}
