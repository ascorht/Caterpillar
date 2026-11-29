using UnityEngine;

namespace CaterpillarPrototype
{
    public sealed class PrototypeBootstrap : MonoBehaviour
    {
        [SerializeField] private LevelGenerator generator;
        [SerializeField] private GameSession session;
        [SerializeField] private PlayerController player;
        [SerializeField] private SilkController silk;
        [SerializeField] private PrototypeHUD hud;
        [SerializeField] private CameraFollow cameraFollow;

        private void Awake()
        {
            if (generator == null || session == null || player == null || silk == null || hud == null || cameraFollow == null)
            {
                Debug.LogError("Prototype scene references are missing. Check the Caterpillar Prototype component in SampleScene.", this);
                enabled = false;
                if (player != null) player.enabled = false;
                if (silk != null) silk.enabled = false;
                return;
            }
            player.Initialize(session);
            silk.Initialize(player);
            player.SetSilk(silk);
            session.Initialize(player, generator.GroundY);
            hud.Initialize(session, player, silk);
            cameraFollow.target = player.transform;
            generator.GenerateLevel();
        }
    }
}
