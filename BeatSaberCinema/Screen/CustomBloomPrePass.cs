using UnityEngine;
using UnityEngine.Rendering;

namespace BeatSaberCinema
{
	internal class CustomBloomPrePass : Legato.Rendering.BloomMeshPass
	{
		private Renderer _renderer = null!;
		private Mesh _mesh = null!;
		private MaterialPropertyBlock _properties = null!;
		private static readonly int BloomStrength = Shader.PropertyToID("_BloomStrength");
		private float? _bloomIntensityConfigSetting;
		private Vector2 _screenDimensions = Vector2.one;

		private void Awake()
		{
			_properties = new MaterialPropertyBlock();
#if !LEGATO_BEFORE_MULTIPLAYER
			_executionTimeType = ExecutionTimeType.BeforeBlur;
#endif
			_renderer = GetComponent<Renderer>();
			UpdateMesh();
		}

		public void UpdateMesh() => _mesh = GetComponent<MeshFilter>().sharedMesh;
		public void UpdateScreenDimensions(float width, float height) => _screenDimensions = new Vector2(width, height);
		public void SetBloomIntensityConfigSetting(float? bloomIntensity) => _bloomIntensityConfigSetting = bloomIntensity;

		protected override bool TryGetDraw(Matrix4x4 viewMatrix, out Mesh mesh, out Matrix4x4 model, out Material material, out MaterialPropertyBlock properties)
		{
			mesh = _mesh;
            model = transform.localToWorldMatrix;
            material = _renderer != null ? _renderer.sharedMaterial : null!;
            properties = _properties;
			var intensity = Mathf.Clamp(_bloomIntensityConfigSetting ?? SettingsStore.Instance.BloomIntensity / 100f, 0f, 2f);
			if (intensity == 0 || _renderer == null || !_renderer.enabled || _mesh == null || _renderer.sharedMaterial == null) return false;
			var cameraPosition = viewMatrix.inverse.MultiplyPoint(Vector3.zero);
			var distance = Vector3.Distance(transform.position, cameraPosition);
			var area = Mathf.Max(0.001f, _screenDimensions.x * _screenDimensions.y);
			var boost = 0.045f * Mathf.Sqrt(Mathf.Max(0.001f, distance) / Mathf.Sqrt(area)) * Mathf.Sqrt(intensity);
			_renderer.GetPropertyBlock(_properties);
			_properties.SetFloat(BloomStrength, boost);
            return true;
		}
	}
}
