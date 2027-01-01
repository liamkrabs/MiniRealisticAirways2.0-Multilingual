using UnityEngine;

namespace MiniRealisticAirways;

// 每架飞机的状态持有一份投影。仪表和预警共享它，不依赖 Mono 弱键表。
internal struct AircraftViewport
{
	private int frame_;
	private Camera camera_;
	private Vector3 cameraPosition_;
	private Vector3 position_;
	private bool visible_;

	internal static bool IsVisible(Aircraft aircraft, Camera camera)
	{
		if (aircraft == null || camera == null) return false;
		Vector3 position = aircraft.gameObject.transform.position;
		// 组件初始化或拆除期间仍可直接判断，无需创建状态或保留飞机引用。
		if (!AircraftState.GetAircraftState(aircraft, out var state)) return Project(camera, position);
		return state.viewport_.Check(camera, position);
	}

	private bool Check(Camera camera, Vector3 position)
	{
		int frame = Time.frameCount;
		Vector3 cameraPosition = camera.transform.position;
		if (frame_ != frame || camera_ != camera
			|| cameraPosition_.x != cameraPosition.x || cameraPosition_.y != cameraPosition.y || cameraPosition_.z != cameraPosition.z
			|| position_.x != position.x || position_.y != position.y || position_.z != position.z)
		{
			visible_ = Project(camera, position);
			frame_ = frame;
			camera_ = camera;
			cameraPosition_ = cameraPosition;
			position_ = position;
		}
		return visible_;
	}

	private static bool Project(Camera camera, Vector3 position)
	{
		Vector2 viewport = camera.WorldToViewportPoint(position);
		return viewport.x >= 0f && viewport.x <= 1f && viewport.y >= 0f && viewport.y <= 1f;
	}
}
