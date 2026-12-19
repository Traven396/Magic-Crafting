using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

public class DynamicHandSpriteBrain : MonoBehaviour
{
    [SerializeField] RawImage RightHandRender;
    [SerializeField] Renderer RightHandVisual;
    [SerializeField] RawImage LeftHandRender;
    [SerializeField] Renderer LeftHandVisual;

    [SerializeField] int FPS;

    private RenderTexture renderTex;
    private Camera selfCamera;

    float fpsTimeStep => 1f / FPS;
    float fpsTimer;

    //Every time the camera moves 45 degrees we force a render snapshot of it, and then display that into a texture of the hand sprite renderer
    //Would need to keep track of the last angle we had checked, and then compare to it for the angle, and then snapshot once we are far enough from that.
    //Need to figure out how to reduce texture size and make it look pixelated.
    //Sprite would still turn towards player at all times, that way the sprite is always visible.

    int RenderLayer;
    int PlayerLayer;

    private void Awake()
    {
        selfCamera = GetComponent<Camera>();
        renderTex = new RenderTexture(256, 256, 16);

        renderTex.filterMode = FilterMode.Point;

        selfCamera.targetTexture = renderTex;

        RenderLayer = LayerMask.NameToLayer("TempRenderLayer");
        PlayerLayer = LayerMask.NameToLayer("Player");
    }
    private void Update()
    {
        fpsTimer += Time.deltaTime;
        if(fpsTimer >= fpsTimeStep)
        {
            fpsTimer = 0f;
            RenderRightHand();
            RenderLeftHand();
        }
    }
    [ContextMenu("Render Right Hand")]
    public void RenderRightHand()
    {
        transform.position = Camera.main.transform.position;

        if (RightHandVisual)
            transform.LookAt(RightHandVisual.transform);

        //RightHandVisual.gameObject.layer = RenderLayer;
        RightHandVisual.enabled = true;
        selfCamera.Render();
        RightHandVisual.enabled = false;
        //RightHandVisual.gameObject.layer = PlayerLayer;

        Texture2D tex = new Texture2D(renderTex.width, renderTex.height, TextureFormat.RGBA32, false);
        RenderTexture.active = renderTex;

        tex.ReadPixels(new Rect(0, 0, renderTex.width, renderTex.height), 0, 0);
        tex.Apply();

        RightHandRender.texture = tex;
    }

    [ContextMenu("Render Left Hand")]
    public void RenderLeftHand()
    {
        transform.position = Camera.main.transform.position;

        if (LeftHandVisual)
            transform.LookAt(LeftHandVisual.transform);

        //LeftHandVisual.gameObject.layer = RenderLayer;
        LeftHandVisual.enabled = true;
        selfCamera.Render();
        LeftHandVisual.enabled = false;
        //LeftHandVisual.gameObject.layer = PlayerLayer;

        Texture2D tex = new Texture2D(renderTex.width, renderTex.height, TextureFormat.RGBA32, false);
        RenderTexture.active = renderTex;

        tex.ReadPixels(new Rect(0, 0, renderTex.width, renderTex.height), 0, 0);
        tex.Apply();

        LeftHandRender.texture = tex;
    }
}
