using Dalamud.Plugin.Services;
using System;
using System.Linq;
using System.Text.Json.Serialization;
using WoLightning.WoL_Plugin.Util;

namespace WoLightning.WoL_Plugin.Game.Rules.PVE
{
    [Serializable]
    public class PartyWipes : RuleBase
    {
        override public string Name { get; } = "Party wipe";
        override public string Description { get; } = "Triggers whenever the entire Party dies.";
        override public RuleCategory Category { get; } = RuleCategory.PVE;

        [JsonIgnore] int currentPartySize = 0;
        [JsonIgnore] bool[] DeadPlayerIndex = [false, false, false, false, false, false, false, false]; //how do i polyfill
        [JsonIgnore] bool isTriggered = false;
        [JsonIgnore] int runCheckIn = 0;

        [JsonConstructor]
        public PartyWipes() { }
        public PartyWipes(Plugin plugin) : base(plugin)
        {
        }

        override public void Start()
        {
            if (IsRunning) return;
            IsRunning = true;
            Service.Framework.Update += Check;
        }

        override public void Stop()
        {
            if (!IsRunning) return;
            IsRunning = false;
            Service.Framework.Update -= Check;
        }

        private void Check(IFramework framework)
        {
            try
            {
                runCheckIn--;

                if (runCheckIn > 0)
                    return;

                runCheckIn = 180;

                if (Service.ObjectTable.LocalPlayer == null || 
                    Service.PartyList == null || 
                    Service.PartyList.Length == 0 || 
                    !Service.ObjectTable.LocalPlayer.StatusFlags.HasFlag(Dalamud.Game.ClientState.Objects.Enums.StatusFlags.InCombat)) 
                    return;


                if(Service.PartyList.Count != currentPartySize)
                {
                    DeadPlayerIndex = [false, false, false, false, false, false, false, false];
                    currentPartySize = Service.PartyList.Count;
                    isTriggered = false;
                    return;
                }


                int i = -1;
                foreach (var Player in Service.PartyList)
                {
                    i++;
                    if (Player == null) continue;
                    var PlayerObject = Player.GameObject;
                    if (PlayerObject == null) continue;

                    //player is dead
                    if (PlayerObject.IsDead && !DeadPlayerIndex[i]) { 
                        DeadPlayerIndex[i] = true; 
                    }

                    //player got revived - somehow
                    if (!PlayerObject.IsDead && DeadPlayerIndex[i]) { 
                        DeadPlayerIndex[i] = false; 
                        isTriggered = false; 
                    }
                }

                if (!isTriggered)
                {
                    int deadAmount = 0;
                    foreach (var deadPlayer in DeadPlayerIndex)
                    {
                        if (deadPlayer) deadAmount++;
                    }

                    if (deadAmount < currentPartySize)
                        return;

                    Trigger("The party is wiped!");
                    isTriggered = true;
                }

            }
            catch (Exception e) { Logger.Error(Name + " Check() failed."); Logger.Error(e.Message); if (e.StackTrace != null) Logger.Error(e.StackTrace); }
        }


    }
}
