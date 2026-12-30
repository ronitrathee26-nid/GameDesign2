using System.Collections.Generic;
using UnityEngine;

public class ArenaShapes : MonoBehaviour
{
    [System.Serializable]
    public class Shape
    {
        public int sides;
        public float radius, width, turn;
        public Shape(int s, float r, float w, float t = 0) { sides = s; radius = r; width = w; turn = t; }
    }

    public ChainControl control;
    public BoxCollider2D wallPrefab;
    public Rigidbody2D[] balls;
    public float thickness = 0.25f;
    public float[] changeTimes = { 10, 20, 40, 60, 80, 100 };
    public Shape[] shapes =
    {
        new Shape(4, 7f, 1.4f),      // rectangle
        new Shape(6, 6f, 1.25f),     // hexagon
        new Shape(8, 5.8f, 1.2f),    // octagon
        new Shape(3, 6.5f, 1.3f),    // triangle
        new Shape(5, 6f, 1.25f),     // pentagon
        new Shape(24, 5.5f, 1.2f),   // circle
        new Shape(4, 6f, 1.3f, 45f)  // diamond
    };

    List<BoxCollider2D> walls = new List<BoxCollider2D>();
    float time;
    int level;

    void Start() { Build(shapes[0]); }

    void Update()
    {
        if (control.boxes.Count <= 1) return;
        time += Time.deltaTime;

        if (level < changeTimes.Length && level + 1 < shapes.Length && time >= changeTimes[level])
        {
            level++;
            Build(shapes[level]);
            MoveEverythingInside();
        }
    }

    void Build(Shape shape)
    {
        foreach (BoxCollider2D old in walls)
        {
            old.gameObject.SetActive(false);
            Destroy(old.gameObject);
        }
        walls.Clear();

        for (int i = 0; i < shape.sides; i++)
        {
            Vector2 a = Corner(shape, i);
            Vector2 b = Corner(shape, i + 1);
            Vector2 edge = b - a;

            BoxCollider2D wall = Instantiate(wallPrefab, transform);
            wall.transform.localPosition = (a + b) / 2;
            wall.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(edge.y, edge.x) * Mathf.Rad2Deg);
            wall.transform.localScale = new Vector3(edge.magnitude + thickness, thickness, 1);
            walls.Add(wall);
        }

        control.walls = walls.ToArray();
        Physics2D.SyncTransforms();
    }

    Vector2 Corner(Shape s, int i)
    {
        float angle = (-90f - 180f / s.sides + i * 360f / s.sides + s.turn) * Mathf.Deg2Rad;
        return new Vector2(Mathf.Cos(angle) * s.radius * s.width, Mathf.Sin(angle) * s.radius);
    }

    public Vector2 Inward(Transform wall)
    {
        Vector2 n = wall.up;
        return Vector2.Dot(transform.position - wall.position, n) < 0 ? -n : n;
    }

    public Vector2 KeepInside(Vector2 p, float margin)
    {
        for (int pass = 0; pass < 2; pass++)
        {
            foreach (BoxCollider2D wall in walls)
            {
                Vector2 n = Inward(wall.transform);
                Vector2 face = (Vector2)wall.transform.position + n * thickness / 2;
                float d = Vector2.Dot(p - face, n);
                if (d < margin) p += n * (margin - d);
            }
        }
        return p;
    }

    void MoveEverythingInside()
    {
        foreach (GameObject box in control.boxes)
        {
            Rigidbody2D rb = box.GetComponent<Rigidbody2D>();
            rb.position = KeepInside(rb.position, 0.5f);
        }
        foreach (Rigidbody2D ball in balls) ball.position = KeepInside(ball.position, 0.6f);

        control.OnShapeChanged();
    }
}