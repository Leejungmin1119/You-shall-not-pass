using UnityEngine;
using UnityEngine.UI;

/// <summary>변하는 점수와 표를 종이 위에 그은 선으로 표시한다. 선 모양은 프레임마다 바뀌지 않는다.</summary>
[RequireComponent(typeof(CanvasRenderer))]
public sealed class MatchResultSketchGraphic : MaskableGraphic
{
    public enum Drawing { ScoreBar, ScoreGuides, Table }

    private Drawing drawing;
    private Color playerColor;
    private float filledPoints;
    private int columns;
    private int seed;
    private static readonly Color Ink = new(0.25f, 0.20f, 0.32f);

    /// <summary>내용이 만들어지거나 바뀔 때만 정적인 선 메시를 다시 구성한다.</summary>
    public void Configure(Drawing kind, Color tint, int value = 0, int playerColumns = 1, int variation = 0)
    {
        drawing = kind;
        playerColor = tint;
        filledPoints = Mathf.Clamp(value, 0, 20);
        columns = Mathf.Clamp(playerColumns, 1, 4);
        seed = variation;
        raycastTarget = false;
        SetVerticesDirty();
    }

    /// <summary>점수 칸의 색연필 채색량을 갱신한다. 틀의 형태와 이미 칠한 점수는 유지한다.</summary>
    public void SetFilledPoints(float value)
    {
        float next = Mathf.Clamp(value, 0f, 20f);

        if (Mathf.Approximately(filledPoints, next))
            return;

        filledPoints = next;
        SetVerticesDirty();
    }

    /// <summary>같은 수치에는 항상 같은 선을 사용해 화면이 흔들리지 않게 한다.</summary>
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Rect rect = GetPixelAdjustedRect();

        switch (drawing)
        {
            case Drawing.ScoreBar: DrawScore(mesh, rect); break;
            case Drawing.ScoreGuides: DrawGuides(mesh, rect); break;
            case Drawing.Table: DrawTable(mesh); break;
        }
    }

    /// <summary>빈 칸까지 20칸을 모두 그리고, 색연필 재질로 증가한 칸의 색을 겹쳐 채운다.</summary>
    private void DrawScore(VertexHelper mesh, Rect rect)
    {
        Vector2 bottomLeft = ScoreBoundary(rect, 0, false);
        Vector2 topLeft = ScoreBoundary(rect, 0, true);
        ScoreOutline(mesh, bottomLeft, topLeft, 2.5f, WithAlpha(Ink, 0.9f), 0);

        for (int cell = 0; cell < 20; cell++)
        {
            Vector2 bottomRight = ScoreBoundary(rect, cell + 1, false);
            Vector2 topRight = ScoreBoundary(rect, cell + 1, true);
            float fill = Mathf.Clamp01(filledPoints - cell);
            bool filled = fill > 0f;

            if (filled)
            {
                FillCell(mesh, bottomLeft, topLeft, topRight, bottomRight, playerColor, fill, cell);
            }

            Color border = WithAlpha(Ink, filled ? 1f : 0.78f);
            // 위·아래·구분선의 필압을 따로 정한다. 칠하는 중에도 틀의 굵기와 모양은 고정한다.
            int line = cell * 3 + 1;
            ScoreOutline(mesh, topLeft, topRight, Mathf.Lerp(1.7f, 2.2f, Grain(line, 1)), border, line);
            ScoreOutline(mesh, bottomLeft, bottomRight, Mathf.Lerp(1.6f, 2.15f, Grain(line, 2)), border, line + 1);
            ScoreOutline(mesh, bottomRight, topRight, Mathf.Lerp(1.3f, 1.9f, Grain(line, 3)), border, line + 2);
            bottomLeft = bottomRight;
            topLeft = topRight;
        }
    }

    /// <summary>정돈된 직사각형에 손으로 그린 정도의 작은 오차만 더한다. 점수 눈금과 전체 길이는 유지한다.</summary>
    private Vector2 ScoreBoundary(Rect rect, int boundary, bool top)
    {
        bool end = boundary == 0 || boundary == 20;
        float unit = rect.width / 20f;
        float shift = boundary % 5 == 0 ? 0f : (Grain(boundary, 10) - 0.5f) * unit * 0.04f;
        float tilt = end ? 0f : (Grain(boundary, 11) - 0.5f) * unit * 0.025f;
        float x = rect.xMin + unit * boundary + shift + (top ? tilt : -tilt);
        float inset = Mathf.Min(9f, rect.height * 0.15f);
        float baseY = top ? rect.yMax - inset : rect.yMin + inset;
        float wobble = (Grain(boundary, top ? 12 : 13) - 0.5f) * inset * 0.14f;
        return new Vector2(x, baseY + wobble);
    }

    /// <summary>규칙적인 파형 대신 고정 해시로 각 선의 굴곡과 필압을 정한다. 전역 난수는 사용하지 않는다.</summary>
    private float Grain(int index, int channel)
    {
        unchecked
        {
            uint hash = (uint)index * 0x9E3779B9u ^ (uint)channel * 0x85EBCA6Bu ^ (uint)seed * 0xC2B2AE35u;
            hash ^= hash >> 16;
            hash *= 0x7FEB352Du;
            hash ^= hash >> 15;
            hash *= 0x846CA68Bu;
            hash ^= hash >> 16;
            return (hash & 0x00FFFFFFu) / 16777215f;
        }
    }

    /// <summary>한 선 안에서도 눌렀다 뗀 듯 굵기가 이어서 변한다. 끝점은 공유해 칸 사이 틈을 막는다.</summary>
    private void ScoreOutline(VertexHelper mesh, Vector2 from, Vector2 to, float width, Color tint, int line)
    {
        Vector2 delta = to - from;
        Vector2 normal = delta.sqrMagnitude > 0.001f ? new Vector2(-delta.y, delta.x).normalized : Vector2.up;
        int sections = Mathf.Max(2, Mathf.CeilToInt(delta.magnitude / 11f));
        Vector2 previous = from;
        float previousWidth = width * Mathf.Lerp(0.82f, 1.18f, Grain(line, 30));

        for (int section = 1; section <= sections; section++)
        {
            int sample = line * 67 + section;
            float t = section / (float)sections;
            float bend = section == sections ? 0f : (Grain(sample, 31) - 0.5f) * 0.65f;
            Vector2 point = Vector2.Lerp(from, to, t) + normal * bend;
            float nextWidth = width * Mathf.Lerp(0.82f, 1.18f, Grain(sample, 32));
            Segment(mesh, previous, point, previousWidth, tint, nextWidth);
            previous = point;
            previousWidth = nextWidth;
        }
    }

    /// <summary>X·Y축 실선 없이 5점 간격의 옅은 점선 안내만 표시한다.</summary>
    private void DrawGuides(VertexHelper mesh, Rect rect)
    {
        for (int column = 1; column <= 4; column++)
        {
            float x = Mathf.Lerp(rect.xMin, rect.xMax, column / 4f);
            for (float y = rect.yMin; y < rect.yMax; y += 14f)
                Stroke(mesh, new Vector2(x, y), new Vector2(x, Mathf.Min(rect.yMax, y + 5f)),
                    column == 4 ? 1.8f : 1.2f, WithAlpha(Ink, column == 4 ? 0.7f : 0.28f));
        }
    }

    /// <summary>상세 통계의 항목 구분선과 행 안내선을 가볍게 그린다.</summary>
    private void DrawTable(VertexHelper mesh)
    {
        Stroke(mesh, new Vector2(-330, -255), new Vector2(-330, 280), 2.3f, Ink);
        Stroke(mesh, new Vector2(-620, 222), new Vector2(620, 222), 1.7f, WithAlpha(Ink, 0.5f));

        for (int row = 0; row < 6; row++)
            Stroke(mesh, new Vector2(-620, 137 - row * 77), new Vector2(620, 137 - row * 77),
                0.9f, WithAlpha(Ink, 0.17f));

        for (int column = 1; column < columns; column++)
        {
            float x = -315 + 900f * column / columns;
            for (float y = -250; y < 285; y += 18)
                Stroke(mesh, new Vector2(x, y), new Vector2(x, y + 4), 1f, WithAlpha(Ink, 0.16f));
        }
    }

    /// <summary>길이에 따라 선을 나누고 작은 고정 굴곡을 준다. 무작위 값은 매 프레임 만들지 않는다.</summary>
    private void Stroke(VertexHelper mesh, Vector2 from, Vector2 to, float width, Color tint)
    {
        Vector2 delta = to - from;
        Vector2 normal = delta.sqrMagnitude > 0.001f ? new Vector2(-delta.y, delta.x).normalized : Vector2.up;
        int sections = Mathf.Max(1, Mathf.CeilToInt(delta.magnitude / 18f));
        Vector2 previous = from;
        float phase = from.x * 0.073f + from.y * 0.037f + seed * 0.83f;

        for (int section = 1; section <= sections; section++)
        {
            float t = section / (float)sections;
            float offset = section == sections ? 0 : Mathf.Sin(phase + section * 1.7f) * 0.65f;
            Vector2 point = Vector2.Lerp(from, to, t) + normal * offset;
            Segment(mesh, previous, point, width * (1f + Mathf.Sin(phase + section) * 0.08f), tint);
            previous = point;
        }
    }

    /// <summary>선의 양쪽 가장자리에는 반투명 띠를 두어 작은 화면에서도 너무 날카롭지 않게 한다.</summary>
    private void Segment(VertexHelper mesh, Vector2 from, Vector2 to, float width, Color tint, float endWidth = -1f)
    {
        if ((to - from).sqrMagnitude < 0.001f)
            return;

        Vector2 normal = new Vector2(from.y - to.y, to.x - from.x).normalized;
        Color core = tint * color;
        Color edge = core;
        edge.a = 0f;
        int first = mesh.currentVertCount;
        float half = width * 0.5f;
        float endHalf = (endWidth < 0f ? width : endWidth) * 0.5f;
        for (int band = 0; band < 4; band++)
        {
            Color shade = band == 0 || band == 3 ? edge : core;
            float offset = band == 0 ? -half - 0.7f : band == 1 ? -half : band == 2 ? half : half + 0.7f;
            mesh.AddVert(from + normal * offset, shade, Vector2.zero);
            float endOffset = band == 0 ? -endHalf - 0.7f : band == 1 ? -endHalf : band == 2 ? endHalf : endHalf + 0.7f;
            mesh.AddVert(to + normal * endOffset, shade, Vector2.zero);
        }
        for (int band = 0; band < 3; band++)
        {
            int start = first + band * 2;
            mesh.AddTriangle(start, start + 1, start + 2);
            mesh.AddTriangle(start + 2, start + 1, start + 3);
        }
    }

    /// <summary>선 대신 색면을 만든다. UV에 칸 내부 좌표·채색량·고정 씨앗을 담아 색연필 재질에 전달한다.</summary>
    private void FillCell(VertexHelper mesh, Vector2 bottomLeft, Vector2 topLeft,
        Vector2 topRight, Vector2 bottomRight, Color tint, float progress, int cell)
    {
        int first = mesh.currentVertCount;
        UIVertex vertex = UIVertex.simpleVert;
        vertex.color = tint * color;
        float variation = seed * 37f + cell * 11f + 1f;

        vertex.position = bottomLeft;
        vertex.uv0 = new Vector4(0f, 0f, progress, variation);
        mesh.AddVert(vertex);
        vertex.position = topLeft;
        vertex.uv0 = new Vector4(0f, 1f, progress, variation);
        mesh.AddVert(vertex);
        vertex.position = topRight;
        vertex.uv0 = new Vector4(1f, 1f, progress, variation);
        mesh.AddVert(vertex);
        vertex.position = bottomRight;
        vertex.uv0 = new Vector4(1f, 0f, progress, variation);
        mesh.AddVert(vertex);
        mesh.AddTriangle(first, first + 1, first + 2);
        mesh.AddTriangle(first + 2, first + 3, first);
    }

    /// <summary>공유 색상을 바꾸지 않고 선마다 불투명도를 지정한다.</summary>
    private static Color WithAlpha(Color tint, float alpha)
    {
        tint.a = alpha;
        return tint;
    }
}

