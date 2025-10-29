using System.Linq.Expressions;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UIElements;
using Unity.Burst;
using System.Collections.Generic;
using System;
using Unity.Collections.LowLevel.Unsafe;

public class Creator : MonoBehaviour
{
    [SerializeField]
    private GameObject elementsPrefab;

    [SerializeField]
    private int nPoints = 600;
    private Point[] points;

    [SerializeField]
    private NativeArray<float> matrixInteraction;

    [SerializeField]
    private Camera Mcamera;


    [SerializeField]
    private int nTypes = 5;

    private Zone[] zones;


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



    [BurstCompile(CompileSynchronously = true)]
    private struct UpdateJob : IJobParallelFor
    {
        public NativeArray<Point.Data> points;
        [ReadOnly] public NativeArray<Vector2> pointsData;
        [ReadOnly] public NativeArray<int> types;

        [ReadOnly] public NativeArray<float> matrix;

        //
        public float bPoint;
        public float cPoint;

        public float m0;

        public float m1;
        public float q1;

        public float m2;
        public float q2;


        public float boundX;
        public float boundY;

        public float deltaTime;
        public int nTypes;


        public void Execute(int index)
        {
            Point.Data point = points[index];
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

            point.position += 0.2f * deltaTime  * direction;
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

            points[index] = point;

        }

        private float EvaluateForce(float distance, float repulsionCoefficient = 1f)
        {

            if (distance <= bPoint)
            {
                return m0 * distance - 1;
            }
            else if(distance < 1)
            {
                return repulsionCoefficient * (1 - (math.abs(2 * distance - 1 - bPoint) / (1 - bPoint)));
            }
            else
            {
                return 0;
            }
            /*else if (distance <= cPoint)
            {
                return repulsionCoefficient * m1 * distance + repulsionCoefficient * q1;
            }
            else
            {
                return repulsionCoefficient * m2 * distance + repulsionCoefficient * q2;
            }*/

        }

        public UpdateJob(NativeArray<Point.Data> points, NativeArray<Vector2> positions, NativeArray<int> types, NativeArray<float> matrix, float bPoint, float cPoint, float m0, float m1, float q1, float m2, float q2, float deltaTime, int nTypes, float boundX, float boundY)
        {
            this.points = points;
            pointsData = positions;
            this.types = types;
            this.nTypes = nTypes;

            this.matrix = matrix;
            this.bPoint = bPoint;
            this.cPoint = cPoint;

            this.m0 = m0;
            this.m1 = m1;
            this.m2 = m2;
            this.q1 = q1;
            this.q2 = q2;
            this.deltaTime = deltaTime;
            this.matrix = matrix;

            this.boundX = boundX;
            this.boundY = boundY;

        }
    }



    // Start is called before the first frame update
    void Start()
    {
        zones = new Zone[8];
        points = new Point[nPoints];

        matrixInteraction = new NativeArray<float>(nTypes * nTypes, Allocator.Persistent);

        float offsetX = 4.5f;
        float offsetY = 5f;

        float x = -6.75f;
        float y = 2.5f;

        boundX = 8.888f * sizeWorld / 5f;
        boundY = sizeWorld;

        Mcamera.orthographicSize = sizeWorld;

        for (int i = 0; i < 8; i++)
        {
            if(i != 0 && i % 4 == 0)
            {
                x = -6.75f;
                y -= offsetY;
            }

            Vector2 center = new Vector2(x, y);

            zones[i] = new Zone(center);
            x += offsetX;
        }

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
        NativeArray<Vector2> vector2s = new NativeArray<Vector2>(points.Length, Allocator.TempJob);
        NativeArray<int> types = new NativeArray<int>(points.Length, Allocator.TempJob);
        NativeArray<Point.Data> pointD = new NativeArray<Point.Data>(points.Length, Allocator.TempJob);

        for (int g = 0; g < points.Length; g++)
        {
            pointD[g] = points[g].data;
            vector2s[g] = points[g].position;
            types[g] = (int)points[g].type;
        }

        var job = new UpdateJob(pointD, vector2s, types, matrixInteraction, bPoint, cPoint, m0, m1, q1, m2, q2, Time.deltaTime, nTypes, boundX, boundY);
        var jobHandle = job.Schedule(points.Length, 1);

        jobHandle.Complete();

        foreach (var point in pointD)
        {
            points[point.index].data.position = point.position;
            points[point.index].position = point.position;
            points[point.index].transform.position = point.position;
        }

        vector2s.Dispose();
        types.Dispose();
        pointD.Dispose();

    }

    private void OnDestroy()
    {
        matrixInteraction.Dispose();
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


    private struct Point 
    {
        public struct Data
        {
            public int index;
            public Vector2 position;
            public int type;
            public Vector2 velocity;

            public Data(int index, Vector2 position, int type, Vector2 velocity)
            {
                this.index = index;
                this.position = position;
                this.type = type;
                this.velocity = velocity;
            }
        }
        public int index;

        public Vector2 position;
        public Transform transform;
        public Vector2 velocity;
        public Type type;
        public Data data;

        public Point(int index, Vector2 position, Transform transform, Vector2 velocity, Type type)
        {
            this.index = index;
            data = new Data(index, position, (int)type, velocity);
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
        public int type;
    }

    private struct Zone
    {
        

        public Vector2[] vertex;
        public Vector2 center;
        public List<Point> points;


        public Zone(Vector2 center)
        {
            this.center = center;
            
            vertex = new Vector2[4];
            vertex[0] = center + new Vector2(-2.25f, 2.5f);
            vertex[1] = center + new Vector2(2.25f, 2.5f);
            vertex[2] = center + new Vector2(2.25f, -2.5f);
            vertex[3] = center + new Vector2(-2.25f, -2.5f);
            points = new List<Point>();
        }

        
    }

    
}