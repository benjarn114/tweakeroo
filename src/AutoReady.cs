// "Listo solo" for AFK squads: Ctrl+Shift+L (held only while Fortnite is open, Tracker.MarkKey) saves where the mouse is (the Ready/Play button) and switches it on or off.
// Clicks there once each time Fortnite comes back to the lobby from a match, Delay ms later, only with Fortnite in front;
// first the rewards button, if one was saved with RewardKey.
// Once, not on a timer: in Fortnite the Ready button toggles, so a second click would undo it (or cancel matchmaking).
using System;
using System.Runtime.InteropServices;
using System.Threading;

namespace Tablero
{
    public static class AutoReady
    {
        public const string Key = "Ctrl+Shift+L";
        public const int Delay = 20000; // the lobby shows rewards and loads its buttons first
        [DllImport("user32.dll")] static extern bool GetCursorPos(out Pt p);
        [DllImport("user32.dll")] static extern bool SetCursorPos(int x, int y);
        struct Pt { public int X, Y; }

        public const string RewardKey = "Ctrl+Shift+K";
        static Pt at, reward;
        static volatile bool hasReward;
        static Thread thread;
        static volatile bool stop;

        public static bool On { get { return thread != null; } }

        // UI thread (RewardKey): the button that closes the rewards screen, clicked before Ready. Kept until the app closes.
        public static void SaveReward()
        {
            GetCursorPos(out reward);
            hasReward = true;
            Sound.Effect("toggle-on");
        }

        static void Click(Pt p)
        {
            SetCursorPos(p.X, p.Y);
            Thread.Sleep(80);
            Macros.Send(new Act(1, true));
            Thread.Sleep(60);
            Macros.Send(new Act(1, false));
        }

        // UI thread (the shortcut).
        public static void Toggle()
        {
            if (On) { Stop(); Sound.Effect("toggle-off"); return; }
            GetCursorPos(out at);
            stop = false;
            thread = new Thread(Loop) { IsBackground = true, Name = "listo" };
            thread.Start();
            Sound.Effect("toggle-on");
        }

        public static void Stop()
        {
            stop = true;
            Thread t = thread;
            if (t != null) t.Join(2000);
            thread = null;
        }

        // Pure, for the self-test: armed after any time out of the lobby; true = click now.
        public static bool Step(bool lobby, int now, ref bool armed, ref int since)
        {
            if (!lobby) { armed = true; since = 0; return false; }
            if (!armed) return false;
            if (since == 0) since = now == 0 ? 1 : now;
            if (now - since < Delay) return false;
            armed = false;
            return true;
        }

        static void Loop()
        {
            // Not armed at start: it is switched on in the lobby, likely already Ready.
            bool armed = false;
            int since = 0;
            while (!stop)
            {
                if (Step(Macros.InLobby(), Environment.TickCount, ref armed, ref since))
                {
                    if (Macros.Front())
                    {
                        if (hasReward) { Click(reward); Thread.Sleep(3000); } // shortcut: a blind click; if no rewards showed, it lands on the lobby
                        Click(at);
                    }
                    else { armed = true; since = 0; } // Fortnite behind another window: try again in Delay
                }
                Thread.Sleep(1000);
            }
        }
    }
}
