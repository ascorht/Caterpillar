using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace CaterpillarPrototype
{
    public sealed class PrototypeHUD : MonoBehaviour
    {
        private GameSession session; private PlayerController player; private SilkController silk;
        public void Initialize(GameSession s, PlayerController p, SilkController thread) { session = s; player = p; silk = thread; }
        private void OnGUI()
        {
            if (player == null) return;
            GUI.Box(new Rect(12, 12, 390, 154), "CATERPILLAR DESCENT");
            GUI.Label(new Rect(24, 38, 370, 22), $"Health: {player.Health:0} / {player.Stats.maxHealth:0}    Stamina: {player.Stamina:0} / {player.Stats.maxStamina:0}");
            GUI.Label(new Rect(24, 60, 370, 22), $"Depth: {Mathf.Clamp(-player.transform.position.y, 0, -session.GroundY):0} / {-session.GroundY:0}    Time: {session.ElapsedTime:0}s");
            GUI.Label(new Rect(24, 82, 370, 22), "A/D move or swing | Space jump | R restart");
            GUI.Label(new Rect(24, 104, 370, 22), "Hold LMB to extend silk. Release LMB to launch.");
            GUI.Label(new Rect(24, 126, 370, 22), "With LMB held, hold RMB to reel. Let go of RMB to extend.");
            if (session.State != GameState.Playing)
            {
                GUI.Box(new Rect(Screen.width / 2f - 150, Screen.height / 2f - 45, 300, 90), session.State == GameState.Won ? "GROUND REACHED!" : "GAME OVER");
                GUI.Label(new Rect(Screen.width / 2f - 110, Screen.height / 2f, 220, 25), "Press R to restart");
            }
        }
    }
}

