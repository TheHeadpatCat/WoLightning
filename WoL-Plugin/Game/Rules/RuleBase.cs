using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using WoLightning.Util.Types;
using WoLightning.WoL_Plugin.Util;

namespace WoLightning.WoL_Plugin.Game.Rules
{

    public enum RuleCategory
    {
        Unknown = 0,
        General = 1,
        Social = 2,
        PVE = 3,
        PVP = 4,
        Misc = 5,
        Master = 6,
    }

    [Serializable]
    abstract public class RuleBase : IDisposable
    {
        [JsonIgnore] abstract public string Name { get; }
        [JsonIgnore] abstract public string Description { get; }
        [JsonIgnore] virtual public string Hint { get; }
        [JsonIgnore] abstract public RuleCategory Category { get; }
        [JsonIgnore] virtual public bool hasOptions { get; } = true;
        [JsonIgnore] virtual public bool hasAdvancedOptions { get; } = false;
        [JsonIgnore] virtual public bool hasExtraButton { get; } = false;
        [JsonIgnore] virtual public string CreatorName { get; }

        virtual public ShockOptions ShockOptions { get; set; } = new();

        virtual public bool IsEnabled { get; set; } // True when the User has it checked as "On"
        [NonSerialized] public bool IsRunning;      // True when we are actually running the "Check" function

        virtual public bool IsLocked { get; set; }

        [NonSerialized] protected Plugin Plugin;
        [NonSerialized] public Action<ShockOptions> Triggered;
        [NonSerialized] protected RuleUI RuleUI;

        [NonSerialized] protected List<int> DurationArray = [100, 300, 500, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10];
        [NonSerialized] protected string[] DurationArrayString = ["0.1s", "0.3s", "0.5s", "1s", "2s", "3s", "4s", "5s", "6s", "7s", "8s", "9s", "10s"];


        [JsonConstructor]
        protected RuleBase()
        {

        }

        protected RuleBase(Plugin plugin)
        {
            setPlugin(plugin);
        }

        virtual public void setPlugin(Plugin plugin)
        {
            this.Plugin = plugin;
            RuleUI = new RuleUI(plugin, this);
            if (ShockOptions == null) ShockOptions = new ShockOptions();
        }

        virtual public void setEnabled(bool enabled)
        {
            IsEnabled = enabled;
            if (IsEnabled && !IsRunning && Plugin.IsEnabled) Start();
            if (!IsEnabled && IsRunning) Stop();
        }

        virtual public void Start()
        {
            Logger.Log(2, Name + ".Start() is not Implemented");
        }

        virtual public void Stop()
        {
            Logger.Log(2, Name + ".Stop() is not Implemented");
        }

        virtual public void Trigger(string Text, Player? source = null, ShockOptions? overrideOptions = null, bool? noNotification = null)
        {
            Logger.Log(2, "Triggered: " + Text);

            if (ShockOptions.hasCooldown() || !IsRunning || Plugin.IsFailsafeActive) { Logger.Log(3, " -> Aborted due to Cooldown."); return; }
            if (source != null && !Plugin.Configuration.ActivePreset.isPlayerAllowedToTrigger(source)) { Logger.Log(3, " -> Aborted due to Permissions."); return; }
            if (!Plugin.Configuration.ActivePreset.AllowRulesInPvP && Service.ClientState.IsPvP) { Logger.Log(3, " -> Aborted due to PVP."); return; }

            if (overrideOptions == null)
            {
                Logger.Log(4, "Triggering with Settings: " + ShockOptions.ToString());
                Logger.Log(4, "Sending to " + Triggered?.GetInvocationList().Length + " subscribers");
                Triggered?.Invoke(ShockOptions);
            }
            else
            {
                Logger.Log(2, overrideOptions);
                overrideOptions.Validate();
                Logger.Log(2, overrideOptions);
                Logger.Log(2, "Executing " + Name + ".Triggered?");
                Logger.Log(2, overrideOptions);
                Triggered?.Invoke(overrideOptions);
            }

            if (noNotification == null || noNotification == false)
            {
                if (Plugin.Configuration.ActivePreset.showTriggerNotifs)
                    Plugin.NotificationHandler.send(Text);

                if (Plugin.Configuration.ActivePreset.showTriggerMessage)
                    Service.ChatGui.PrintError("[WoLightning] " + Text);
            }

            ShockOptions.startCooldown();
            if (Plugin.Configuration.ActivePreset.showCooldownNotifs && ShockOptions.Cooldown > 0)
            {
                Plugin.NotificationHandler.send($"{Name} Cooldown", null, Dalamud.Interface.ImGuiNotification.NotificationType.Info, new TimeSpan(0, 0, (int)ShockOptions.cooldownLeft() + 1));
            }
        }

        virtual public void Draw()
        {
            RuleUI.Draw();
        }
        virtual public void DrawAdvancedOptions()
        {
            throw new NotImplementedException();
        }
        virtual public void DrawExtraButton()
        {
            throw new NotImplementedException();
        }

        public void Dispose()
        {
            Stop();
        }

    }
}
