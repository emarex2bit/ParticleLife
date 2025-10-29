using Unity.Mathematics;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.UIElements;

public class ComputeShaderTest : MonoBehaviour
{
    [SerializeField]
    private ComputeShader shader;
    private ComputeBuffer buffer;
    private ComputeBuffer positionsBff;

    [SerializeField]
    private RawImage image;

    private RenderTexture texture;

    int kernelIndex;

    double width = 4.5;
    double height = 4.5;

    public struct Data
    {
        public double w, h;
        public int screenWidth, screenHeight;
    }

    Data[] data;

    Vector2[] positions;

    // Start is called before the first frame update
    void Start()
    {
        height = width * Screen.height / Screen.width;

        data = new Data[1];
        positions = new Vector2[10];

        for(int i = 0; i < positions.Length; i++)
        {
            positions[i] = new Vector2(UnityEngine.Random.Range(-9f, 9f), UnityEngine.Random.Range(-5f, 5f));
        }
        data[0] = new Data
        {
            w = width,
            h = height,

            screenWidth = Screen.width,
            screenHeight = Screen.height
        };

        buffer = new ComputeBuffer(data.Length, sizeof(double) * 2 + sizeof(int) * 2);

        positionsBff = new ComputeBuffer(positions.Length, sizeof(float) * 2);

        texture = new RenderTexture(Screen.width, Screen.height, 0);

        texture.enableRandomWrite = true;
        texture.Create();

        int kernelIndex = shader.FindKernel("CSMain");

        buffer.SetData(data);
        positionsBff.SetData(positions);

        shader.SetBuffer(kernelIndex, "buffer", buffer);
        shader.SetBuffer(kernelIndex, "positions", positionsBff);

        shader.SetTexture(kernelIndex, "Result", texture);


    }

    // Update is called once per frame
    void Update()
    {
        shader.Dispatch(kernelIndex, Screen.width / 24, Screen.height / 24, 1);

        RenderTexture.active = texture;

        image.material.mainTexture = texture;
    }

    private void OnDestroy()
    {
        buffer.Dispose();

        positionsBff.Dispose();
    }
}
