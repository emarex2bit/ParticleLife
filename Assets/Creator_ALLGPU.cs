using Unity.Burst.Intrinsics;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.UIElements;

public class Creator_ALLGPU : MonoBehaviour
{

    [SerializeField]
    private int nPoints = 600;

    [SerializeField]
    private float[] matrixInteraction;

    [SerializeField]
    private Camera Mcamera;


    [SerializeField]
    private int nTypes = 5;


    [SerializeField]
    private ComputeShader shader;

    public ComputeBuffer matrixR;
    private ComputeBuffer particlesData;
    public ComputeBuffer positions;
    public ComputeBuffer colors;
    public ComputeBuffer types;

    [SerializeField]
    private ParticlesDiplayGPU display;

    //PreProcessing fields
    [SerializeField]
    private float bPoint;
    [SerializeField]
    private float cPoint;

    [SerializeField]
    private float minForceMatrix;

    [SerializeField]
    private float maxForceMatrix;

    [SerializeField]
    private float sizeWorld = 5;
    
    [SerializeField]
    private float scale = 1;

    private float m0;

    private float m1;
    private float q1;

    private float m2;
    private float q2;


    private float boundX;
    private float boundY;

    ComputeBuffer spatialIndices;
    ComputeBuffer spatialOffsets;


    GPUSort gpuSort;

    // Start is called before the first frame update
    void Start()
    {

        matrixInteraction = new float[nTypes * nTypes];


        boundX = 8.888888888f * sizeWorld / 5f;
        boundY = sizeWorld;

        Mcamera.orthographicSize = sizeWorld;


         PreCalculateForceFunctions();





        for (int i = 0; i < nTypes; i++)
        {
            for (int j = 0; j < nTypes; j++)
            {
                matrixInteraction[j * nTypes + i] = UnityEngine.Random.Range(minForceMatrix, maxForceMatrix);
            }

        }

        PointsForGPU[] data = new PointsForGPU[nPoints];

        Vector2[] positions = new Vector2[nPoints];
        float3[] colors = new float3[nTypes];
        int[] types = new int[nPoints];

        for (int i = 0; i < nTypes; i++)
        {
            colors[i] = new float3(UnityEngine.Random.Range(0f, 1f), UnityEngine.Random.Range(0f, 1f),UnityEngine.Random.Range(0f, 1f));
        }


        for (int i = 0; i < nPoints; i++)
        {
            data[i].position = new Vector2(UnityEngine.Random.Range(-boundX, boundX), UnityEngine.Random.Range(-boundY, boundY));
            positions[i] = data[i].position;
            
            data[i].velocity = Vector2.zero;
            data[i].type = i % nTypes;
            types[i] = data[i].type;
        }

        this.positions = new ComputeBuffer(nPoints, sizeof(float) * 2);
        this.positions.SetData(positions);
        shader.SetBuffer(0, "positions", this.positions);
        
        this.colors = new ComputeBuffer(nTypes, sizeof(float) * 3);
        this.colors.SetData(colors);

        this.types = new ComputeBuffer(nPoints, sizeof(int));
        this.types.SetData(types);

        particlesData = new ComputeBuffer(nPoints, sizeof(float) * 4 + sizeof(int));
        particlesData.SetData(data);
        shader.SetBuffer(0, "buffer", particlesData);
        shader.SetBuffer(1, "buffer", particlesData);

        matrixR = new ComputeBuffer(nTypes * nTypes, sizeof(float));
        matrixR.SetData(matrixInteraction);
        shader.SetBuffer(0, "matrixR", matrixR);


        spatialIndices = ComputeHelper.CreateStructuredBuffer<uint3>(nPoints);
        spatialOffsets = ComputeHelper.CreateStructuredBuffer<uint>(nPoints);


        ComputeHelper.SetBuffer(shader, spatialOffsets, "SpatialOffsets", 0, 1);
        ComputeHelper.SetBuffer(shader, spatialIndices, "SpatialIndices", 0, 1);

        shader.SetFloat("bPoint", bPoint);
        shader.SetInt("nPoints", nPoints);
        shader.SetFloat("m0", m0);
        shader.SetFloat("boundX", boundX);
        shader.SetFloat("boundY", boundY);
        shader.SetFloat("scale", scale);
        shader.SetInt("nTypes", nTypes);


        gpuSort = new();
       gpuSort.SetBuffers(spatialIndices, spatialOffsets);


        display.Init(this);
    }

    private void PreCalculateForceFunctions()
    {
        m0 = 1 / bPoint;
        m1 = 1 / (cPoint - bPoint);
        q1 = -m1 * bPoint;
        m2 = 1 / (cPoint - 1);

        q2 = -m2;
    }


    private void Update()
    {



        


        shader.SetFloat("deltaTime", Time.deltaTime);


        int threadGroups = Mathf.CeilToInt(particlesData.count / 1024f);
        
        shader.Dispatch(1, threadGroups, 1, 1);
        gpuSort.SortAndCalculateOffsets();
        shader.Dispatch(0, threadGroups, 1, 1);
        //ComputeHelper.Dispatch(shader, nPoints, kernelIndex: 0);

        /*
        ComputeHelper.Dispatch(shader, nPoints, kernelIndex: 1);


        */


    }

    private void OnDestroy()
    {
        matrixR.Release();
        particlesData.Release();
        positions.Release();
        colors.Release();
        types.Release();
        spatialOffsets.Release();
        spatialIndices.Release();
    }



    public struct Point
    {

        public int index;

        public Vector2 position;
        public Transform transform;
        public Vector2 velocity;
        public Type type;

        public Point(int index, Vector2 position, Transform transform, Vector2 velocity, Type type)
        {
            this.index = index;
            this.position = position;
            this.type = type;
            this.velocity = velocity;
            this.transform = transform;
        }

    }

    public enum Type
    {
        A = 0,
        B = 1,
        C = 2,
        D = 3,
        E = 4,
        F = 5,
        G = 6,
        H = 7,
        I = 8,
        J = 9,
        K = 10,
        L = 11,
        M = 12,
        N = 13,
        O = 14,
        P = 15,
        Q = 16,
        R = 17,
        S = 18,
        T = 19,
        U = 20,
        V = 21,
        W = 22,
        X = 23,
        Y = 24,
        Z = 25,
    }



    private Color GetColorFromType(Type type)
    {
        switch (type)
        {
            case Type.A:
                return new Color32(255, 0, 0, 255);
            case Type.B:
                return new Color32(0, 255, 0, 255);
            case Type.C:
                return new Color32(0, 0, 255, 255);
            case Type.D:
                return new Color32(255, 255, 0, 255);
            case Type.E:
                return new Color32(0, 255, 255, 255);
            case Type.F:
                return new Color32(255, 10, 0, 255);
            case Type.G:
                return new Color32(255, 192, 203, 255);
            case Type.H:
                return new Color32(180, 200, 169, 255);
            case Type.I:
                return new Color32(255, 192, 203, 255);
            case Type.J:
                return new Color32(230, 230, 250, 255);
            case Type.K:
                return new Color32(165, 42, 42, 255);
            case Type.L:
                return new Color32(0, 100, 0, 255);
            case Type.M:
                return new Color32(0, 0, 139, 255);
            case Type.N:
                return new Color32(0, 139, 139, 255);
            case Type.O:
                return new Color32(128, 128, 0, 255);
            case Type.P:
                return new Color32(230, 230, 250, 255);
            case Type.Q:
                return new Color32(255, 99, 71, 255);
            case Type.R:
                return new Color32(135, 206, 235, 255);
            case Type.S:
                return new Color32(255, 255, 255, 255);
            case Type.T:
                return new Color32(255, 255, 0, 255);
            case Type.U:
                return new Color32(255, 255, 0, 255);
            case Type.V:
                return new Color32(255, 255, 0, 255);
            case Type.W:
                return new Color32(255, 255, 0, 255);
            case Type.X:
                return new Color32(255, 255, 0, 255);
            case Type.Y:
                return new Color32(255, 255, 0, 255);
            case Type.Z:
                return new Color32(255, 255, 0, 255);
            default:
                return new Color32(255, 255, 0, 255);
        }

    }

    private struct PointsForGPU
    {
        public Vector2 position;
        public Vector2 velocity;
        public int type;
    }


}
