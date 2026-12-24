# Visual check for AC-CHR-06: runs the real level, holds move-forward and saves side-view frames of the player.
# A separate viewport renders the side view, so the game camera still decides the movement direction.
#   tools/play.sh --script tools/visual/capture_walk.gd -- /absolute/output/folder
# Then look at the PNGs (walk_00.png ...). Needs a window, so it cannot run with --headless.
extends SceneTree

const FRAME_COUNT := 8
const FRAME_INTERVAL_SECONDS := 0.08
const SETTLE_SECONDS := 0.8
const RUN_UP_SECONDS := 0.7
const VIEW_SIZE := Vector2i(480, 480)
const CAMERA_DISTANCE := 4.0
const CAMERA_HEIGHT := 1.1
const LOOK_HEIGHT := 1.0
const LEVEL_SCENE := "res://src/features/level/Level.tscn"
const MOVE_ACTION := "move_forward"


func _initialize() -> void:
	var args := OS.get_cmdline_user_args()
	if args.is_empty():
		push_error("Usage: -- /absolute/output/folder")
		quit(1)
		return
	var level: Node = (load(LEVEL_SCENE) as PackedScene).instantiate()
	root.add_child(level)
	Input.mouse_mode = Input.MOUSE_MODE_VISIBLE
	var view := SubViewport.new()
	view.size = VIEW_SIZE
	view.world_3d = root.world_3d
	view.render_target_update_mode = SubViewport.UPDATE_ALWAYS
	var camera := Camera3D.new()
	view.add_child(camera)
	root.add_child(view)
	_capture(level.get_node("Player"), view, camera, args[0])


func _capture(player: CharacterBody3D, view: SubViewport, camera: Camera3D, output_folder: String) -> void:
	var model_side: Node3D = player.get_node("Visual")
	await create_timer(SETTLE_SECONDS).timeout
	Input.action_press(MOVE_ACTION)
	await create_timer(RUN_UP_SECONDS).timeout
	for frame in FRAME_COUNT:
		var position := player.global_position
		camera.global_position = position + model_side.global_transform.basis.x * CAMERA_DISTANCE + Vector3(0, CAMERA_HEIGHT, 0)
		camera.look_at(position + Vector3(0, LOOK_HEIGHT, 0))
		await create_timer(FRAME_INTERVAL_SECONDS).timeout
		view.get_texture().get_image().save_png("%s/walk_%02d.png" % [output_folder, frame])
	Input.action_release(MOVE_ACTION)
	quit()
