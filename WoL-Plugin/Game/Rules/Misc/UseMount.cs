using Dalamud.Bindings.ImGui;
using Dalamud.Game.ClientState.Conditions;
using System;
using System.Text.Json.Serialization;
using System.Timers;
using WoLightning.Util;
using WoLightning.Util.Types;
using WoLightning.WoL_Plugin.Util;

namespace WoLightning.WoL_Plugin.Game.Rules.Misc
{
    [Serializable]
    public class UseMount : RuleBase
    {
        override public string Name { get; } = "Mount up";
        override public string Description { get; } = "Triggers whenever you use a Mount, continues until you get off.";
        override public RuleCategory Category { get; } = RuleCategory.Misc;

        [JsonIgnore] bool isMounted = false;
        [JsonIgnore] TimerPlus isMountedTimer = new();
        [JsonIgnore] int SafetyStop = 0;
        [JsonIgnore] int MaxSafetyStop = 25;

        [JsonConstructor]
        public UseMount() { }
        public UseMount(Plugin plugin) : base(plugin)
        {
        }

        override public void Start()
        {
            if (IsRunning) return;
            IsRunning = true;
            Service.Condition.ConditionChange += Check;
            isMountedTimer.Elapsed += shockUntilUnmount;
        }

        override public void Stop()
        {
            if (!IsRunning) return;
            IsRunning = false;
            Service.Condition.ConditionChange -= Check;
            isMountedTimer.Elapsed -= shockUntilUnmount;
        }

        private void Check(ConditionFlag flag, bool value)
        {
            try
            {
                if (flag == ConditionFlag.Mounted) isMounted = value;
                else return;


                if (isMounted  && !isMountedTimer.Enabled)
                {
                    isMountedTimer.Interval = ShockOptions.Cooldown + ShockOptions.Duration * 1000 + 3000;
                    isMountedTimer.Start();
                    SafetyStop = 0;
                    Trigger("You got onto a Mount!");
                }

            }
            catch (Exception e) { Logger.Error(Name + " Check() failed."); Logger.Error(e.Message); if (e.StackTrace != null) Logger.Error(e.StackTrace); }

        }

        private void shockUntilUnmount(object? sender, ElapsedEventArgs? e)
        {
            if (!isMounted || SafetyStop >= MaxSafetyStop)
            {
                isMountedTimer.Stop();
                SafetyStop = 0;
                return;
            }

            Trigger("You are still mounted!");
            SafetyStop += 1;
        }

    }
}
