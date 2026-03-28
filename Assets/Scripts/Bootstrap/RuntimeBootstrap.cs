using UnityEngine;

public class RuntimeBootstrap : MonoBehaviour
{
    void Start()
    {
        if (!Application.isPlaying)
        {
            return;
        }

        if (GameObject.FindWithTag("Player") == null)
        {
            var player = new GameObject("Player");
            player.tag = "Player";

            var sr = player.AddComponent<SpriteRenderer>();
            Sprite sprite = LoadOrCreateGraySprite();
            sr.sprite = sprite;
            sr.sortingOrder = 0;

            var rb = player.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
            var playerCollider = player.AddComponent<BoxCollider2D>();
            playerCollider.size = new Vector2(0.65f, 0.95f);
            player.AddComponent<ColliderDebugView>();
            player.AddComponent<VerticalSpriteSorter>();

            player.AddComponent<PlayerController>();
            player.AddComponent<PlayerVisual>();
            player.AddComponent<PlayerHeldWeapon>();
            player.AddComponent<PlayerFootsteps>();
            player.transform.position = Vector3.zero;
        }
        else
        {
            var existingPlayer = GameObject.FindWithTag("Player");
            if (existingPlayer != null && existingPlayer.GetComponent<PlayerHeldWeapon>() == null)
            {
                existingPlayer.AddComponent<PlayerHeldWeapon>();
            }

            if (existingPlayer != null && existingPlayer.GetComponent<PlayerFootsteps>() == null)
            {
                existingPlayer.AddComponent<PlayerFootsteps>();
            }
        }

        if (Camera.main == null)
        {
            var camObj = new GameObject("Main Camera");
            var cam = camObj.AddComponent<Camera>();
            camObj.AddComponent<AudioListener>();
            var musicPlayer = camObj.AddComponent<BackgroundMusicPlayer>();
            cam.orthographic = true;
            cam.orthographicSize = 5f;
            camObj.tag = "MainCamera";
            camObj.transform.position = new Vector3(0f, 0f, -10f);
            musicPlayer.musicVolume = 0.4f;

            var cf = camObj.AddComponent<CameraFollow>();
            var playerObj = GameObject.FindWithTag("Player");
            if (playerObj != null)
            {
                cf.target = playerObj.transform;
            }
        }
        else
        {
            var cam = Camera.main.gameObject;
            if (cam.GetComponent<AudioListener>() == null)
            {
                cam.AddComponent<AudioListener>();
            }

            if (cam.GetComponent<BackgroundMusicPlayer>() == null)
            {
                var musicPlayer = cam.AddComponent<BackgroundMusicPlayer>();
                musicPlayer.musicVolume = 0.4f;
            }

            if (cam.GetComponent<CameraFollow>() == null)
            {
                var cf = cam.AddComponent<CameraFollow>();
                var playerObj = GameObject.FindWithTag("Player");
                if (playerObj != null)
                {
                    cf.target = playerObj.transform;
                }
            }
        }
    }

    Sprite LoadOrCreateGraySprite()
    {
        var existing = Resources.Load<Sprite>("proto_pixel");
        if (existing != null)
        {
            return existing;
        }

        Texture2D tex = new Texture2D(32, 32);
        Color32 c = new Color32(160, 160, 160, 255);
        for (int x = 0; x < tex.width; x++)
        {
            for (int y = 0; y < tex.height; y++)
            {
                tex.SetPixel(x, y, c);
            }
        }

        tex.filterMode = FilterMode.Point;
        tex.Apply();
        var rect = new Rect(0, 0, tex.width, tex.height);
        return Sprite.Create(tex, rect, new Vector2(0.5f, 0.5f), 32f);
    }
}
