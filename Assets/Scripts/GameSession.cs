using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace CaterpillarPrototype
{
    public sealed class GameSession : MonoBehaviour
    {
        public GameState State { get; private set; } = GameState.Playing;
        public float ElapsedTime { get; private set; }
        public float GroundY { get; private set; }
        private PlayerController player;
        public void Initialize(PlayerController value, float groundY) { player = value; GroundY = groundY; }
        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame) { Restart(); return; }
            if (State != GameState.Playing || player == null) return;
            ElapsedTime += Time.deltaTime;
            if (player.Grounded && player.transform.position.y <= GroundY + 2f) Win();
            else if (player.transform.position.y < GroundY - 15f) Lose();
        }
        public void Win() { State = GameState.Won; }
        public void Lose() { State = GameState.Lost; }
        public void Restart() { SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex); }
    }
}
