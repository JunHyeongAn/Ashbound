using UnityEngine;

namespace Ashbound.Unity
{
    /// <summary>기준 스프라이트의 발을 고정하고 윗부분을 태양 반대편 지면에 투영한다.</summary>
    internal sealed class ProjectedShadow
    {
        private readonly SpriteRenderer _source;
        private readonly MeshRenderer _renderer;
        private readonly Mesh _mesh;
        private readonly Vector3[] _vertices = new Vector3[4];
        private Sprite _frame;
        private bool _flipped;

        internal ProjectedShadow(SpriteRenderer source, Material material)
        {
            _source = source;
            var child = new GameObject("Sun shadow");
            child.transform.SetParent(source.transform, false);
            _mesh = new Mesh { name = "Shadow quad" };
            _mesh.MarkDynamic();
            _mesh.vertices = _vertices;
            _mesh.triangles = new[] { 0, 1, 2, 2, 1, 3 };
            child.AddComponent<MeshFilter>().sharedMesh = _mesh;
            _renderer = child.AddComponent<MeshRenderer>();
            _renderer.sharedMaterial = material;
            _renderer.sortingOrder = -1;
            _renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var properties = new MaterialPropertyBlock();
            properties.SetTexture("_MainTex", source.sprite.texture);
            _renderer.SetPropertyBlock(properties);
        }

        internal void Project(Vector2 offset, bool visible)
        {
            if (!_renderer) return;
            _renderer.enabled = visible && _source.enabled && _source.sprite != null;
            if (!_renderer.enabled) return;
            if (_frame != _source.sprite || _flipped != _source.flipX)
            {
                _frame = _source.sprite;
                _flipped = _source.flipX;
                // 원본은 패킹하지 않은 FullRect 시트다. 보행 프레임 변경 때만 UV를 갱신한다.
                Rect r = _frame.rect;
                float left = (_flipped ? r.xMax : r.xMin) / _frame.texture.width;
                float right = (_flipped ? r.xMin : r.xMax) / _frame.texture.width;
                float bottom = r.yMin / _frame.texture.height;
                float top = r.yMax / _frame.texture.height;
                _mesh.uv = new[] { new Vector2(left,bottom), new Vector2(right,bottom),
                                   new Vector2(left,top), new Vector2(right,top) };
            }

            Bounds bounds = _frame.bounds;
            Vector3 ray = offset;
            _vertices[0] = Vector3.right * bounds.min.x + ray * bounds.min.y;
            _vertices[1] = Vector3.right * bounds.max.x + ray * bounds.min.y;
            _vertices[2] = Vector3.right * bounds.min.x + ray * bounds.max.y;
            _vertices[3] = Vector3.right * bounds.max.x + ray * bounds.max.y;
            _mesh.vertices = _vertices;
            _mesh.RecalculateBounds();
        }

        internal void Release()
        {
            if (_mesh) Object.Destroy(_mesh);
        }
    }
}
