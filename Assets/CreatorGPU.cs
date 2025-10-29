using Unity.Burst.Intrinsics;
using Unity.Mathematics;
using UnityEngine;

public class CreatorGPU : MonoBehaviour
{
    [SerializeField]
    private GameObject elementsPrefab;

    [SerializeField]
    private int nPoints = 600;
    public Point[] points;

    [SerializeField]
    private float[] matrixInteraction;

    [SerializeField]
    private Camera Mcamera;


    [SerializeField]
    private int nTypes = 5;


    [SerializeField]
    private ComputeShader shader;

    private ComputeBuffer matrixR;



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

    private float m0;

    private float m1;
    private float q1;

    private float m2;
    private float q2;


    private float boundX;
    private float boundY;





            /*Point.Data point = points[index];
            Vector2 direction = Vector2.zero;
            for (int j = 0; j < points.Length; j++)
            {



                float distance = (point.position - pointsData[j]).magnitude;

                if (index != j)
                {
                    if (distance <= 1)
                        direction +=
                                EvaluateForce(
                                    distance,
                                    matrix[point.type + types[j] * nTypes]
                                    )
                                * (pointsData[j] - point.position)
                                .normalized;
                }


            }

            point.position += 0.2f * deltaTime * direction;
            if (point.position.y >= boundY)
            {
                point.position.y = -boundY + 0.2f;
            }

            if (point.position.x >= boundX)
            {
                point.position.x = -boundX + 0.2f;
            }

            if (point.position.y <= -boundY)
            {
                point.position.y = boundY - 0.2f;
            }

            if (point.position.x <= -boundX)
            {
                point.position.x = boundX - 0.2f;
            }
            //point.transform.position = point.position;

            points[index] = point;*/




    // Start is called before the first frame update
    void Start()
    {
        points = new Point[nPoints];

        matrixInteraction = new float[nTypes * nTypes];


        boundX = 8.888f * sizeWorld / 5f;
        boundY = sizeWorld;

        Mcamera.orthographicSize = sizeWorld;


        PreCalculateForceFunctions();

        for (int i = 0; i < points.Length; i++)
        {
            Vector2 pos = new Vector2(UnityEngine.Random.Range(-boundX, boundX), UnityEngine.Random.Range(-boundY, boundY));
            points[i] = new Point(i, pos, Instantiate(elementsPrefab, pos, Quaternion.identity).transform, Vector2.zero, (Type)(i % nTypes));

            points[i].transform.gameObject.GetComponent<SpriteRenderer>().color = GetColorFromType(points[i].type);
        }




        for (int i = 0; i < nTypes; i++)
        {
            for (int j = 0; j < nTypes; j++)
            {
                matrixInteraction[j * nTypes + i] = UnityEngine.Random.Range(minForceMatrix, maxForceMatrix);
            }

        }

        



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


        PointsForGPU[] pointsGPU = new PointsForGPU[nPoints];

        for (int i = 0; i < nPoints; i++)
        {
            pointsGPU[i].position = points[i].position;
            pointsGPU[i].type = (int)points[i].type;
            pointsGPU[i].velocity = points[i].velocity;
        }

        var particlesData = new ComputeBuffer(nPoints, sizeof(float) * 4 + sizeof(int));
        particlesData.SetData(pointsGPU);
        shader.SetBuffer(0, "buffer", particlesData);

        var matrixR = new ComputeBuffer(nTypes * nTypes, sizeof(float));
        matrixR.SetData(matrixInteraction);
        shader.SetBuffer(0, "matrixR", matrixR);

        shader.SetFloat("deltaTime", Time.deltaTime);
        
        

        
        shader.SetFloat("bPoint", bPoint);
        shader.SetInt("nPoints", nPoints);
        shader.SetFloat("m0", m0);

        shader.SetFloat("boundX", boundX);
        shader.SetFloat("boundY", boundY);

        shader.SetInt("nTypes", nTypes);
        int threadGroups = Mathf.CeilToInt(pointsGPU.Length / 1024f);
        shader.Dispatch(0, threadGroups, 1, 1);

        particlesData.GetData(pointsGPU);
        particlesData.Release();
        matrixR.Release();

        for (int i = 0; i < points.Length; i++)
        {
            points[i].transform.position = (Vector3)pointsGPU[i].position;
            points[i].position = pointsGPU[i].position;
            points[i].velocity = pointsGPU[i].velocity;
        }

    }



    private float EvaluateForce(float distance, float repulsionCoefficient = 1f)
    {

        if (distance <= bPoint)
        {
            return m0 * distance - 1;
        }
        else if (distance <= cPoint)
        {
            return repulsionCoefficient * m1 * distance + repulsionCoefficient * q1;
        }
        else
        {
            return repulsionCoefficient * m2 * distance + repulsionCoefficient * q2;
        }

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
