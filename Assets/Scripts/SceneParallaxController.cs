using UnityEngine;

public sealed class SceneParallaxController : MonoBehaviour
{
    [SerializeField] private Transform player;
    [SerializeField] private Transform midground;
    [SerializeField] private Transform props;
    [SerializeField] private float midgroundFactor = -0.035f;
    [SerializeField] private float propsFactor = -0.018f;

    private float playerStartX;
    private Vector3 midgroundStartPosition;
    private Vector3 propsStartPosition;

    private void Awake()
    {
        if (player == null)
        {
            GameObject playerObject = GameObject.Find("Mage_Player");
            player = playerObject != null ? playerObject.transform : null;
        }

        if (midground == null)
        {
            midground = transform.Find("Midground");
        }

        if (props == null)
        {
            props = transform.Find("Props");
        }

        midgroundStartPosition = midground != null ? midground.position : Vector3.zero;
        propsStartPosition = props != null ? props.position : Vector3.zero;
        playerStartX = player != null ? player.position.x : 0f;
    }

    private void LateUpdate()
    {
        if (player == null)
        {
            return;
        }

        float playerDeltaX = player.position.x - playerStartX;
        ApplyParallax(midground, midgroundStartPosition, playerDeltaX, midgroundFactor);
        ApplyParallax(props, propsStartPosition, playerDeltaX, propsFactor);
    }

    private static void ApplyParallax(Transform layer, Vector3 startPosition, float playerDeltaX, float factor)
    {
        if (layer == null)
        {
            return;
        }

        Vector3 position = startPosition;
        position.x += playerDeltaX * factor;
        layer.position = position;
    }
}
