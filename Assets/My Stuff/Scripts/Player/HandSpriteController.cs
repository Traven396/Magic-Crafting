using UnityEngine;

public class HandSpriteController : MonoBehaviour
{

    [SerializeField] SpriteRenderer HandSpriteRenderer;
    [SerializeField] Sprite[] HandSprites;
    Transform targetTransform;

    private void Start()
    {
        targetTransform = Camera.main.transform;
    }

    private void Update()
    {
        Vector3 flattenedTransform = new Vector3(targetTransform.position.x, transform.position.y, targetTransform.position.z);

        float angle = Vector3.SignedAngle(flattenedTransform - transform.position, transform.forward, Vector3.up);

        angle = (angle + 360) % 360;

        int spriteIndex = Mathf.RoundToInt(angle / 45) % 8;

        HandSpriteRenderer.sprite = HandSprites[spriteIndex];
    }
}
