namespace GameMod.Perf
{
    static class Commands
    {
        public static void Register()
        {
            uConsole.RegisterCommand("audio_budget", "Set how many copies of one 3D sound clip can play at once beyond the exempt distance (0 = no cap): audio_budget [n] [exempt metres]", AudioBudget.CmdAudioBudget);
            uConsole.RegisterCommand("perf_particle_trim", "1 = return a pooled effect to its pool when its last particle is dead, 0 = engine timer (system duration)", ParticleLifetime.CmdTrim);
            uConsole.RegisterCommand("perf_item_rest", "1 = stop the network smoothing of an item that has reached its last received position until it moves again, 0 = engine default", ItemSmoothRest.CmdItemRest);
            uConsole.RegisterCommand("perf_tb_light_off", "1 = switch off a remote ship's thunderbolt light when it has faded out, as the engine does for the local ship. 0 = engine default", RemoteThunderboltLight.CmdToggle);
            uConsole.RegisterCommand("perf_mount_filter_cache", "1 = ship effect flashes reuse the weapon mount MeshFilter lists, 0 = engine lookup every frame", ShipEffectMesh.CmdMountFilterCache);
            uConsole.RegisterCommand("perf_effect_mesh_view_skip", "1 = ships outside the camera view do not submit their flash and cloak effect meshes, 0 = engine default", ShipEffectMesh.CmdEffectMeshViewSkip);
            uConsole.RegisterCommand("perf_ship_gui_layout_off", "1 = skip the IMGUI layout pass of every ship's debug OnGUI, 0 = engine default", ShipGuiLayout.CmdShipGuiLayout);
            uConsole.RegisterCommand("framepacing", "Frame limiter and frame interval recorder: framepacing [precise|engine|margin <ms>|stats|reset|dump [file]]", FramePacer.CmdFramePacing);
            uConsole.RegisterCommand("perf_gc_defer", "1 = no automatic garbage collection while the local ship is alive in a match, it runs at death instead, 0 = engine default: perf_gc_defer [0|1] [budget MB]", GcDeferral.CmdGcDefer);
        }
    }
}
