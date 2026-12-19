using UnityEngine;

public class SpriteLookatCamera : MonoBehaviour
{
    [SerializeField] Transform TrackedPosition;
    Transform targetTransform;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        targetTransform = Camera.main.transform;
    }

    private void Update()
    {
        //Vector3 flattenedTransform = new Vector3(targetTransform.position.x, transform.position.y, targetTransform.position.z);
        transform.position = TrackedPosition.position;


        transform.LookAt(targetTransform);
    }

}
