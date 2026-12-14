# Feather Trails

Open Assets/Forest.unity in Unity 6000.6.10f1 and press Play. Choose Explore the valley. The scene, wildlife, collision meshes, lighting and vegetation placements are saved in Edit Mode. The main URP settings are in Assets/Reserve/Daylight.asset and Forward.asset.

Use WASD and mouse to explore. Shift runs, Ctrl sneaks, right mouse zooms and left mouse takes a photo. J opens the journal. Select a saved photo to inspect it. Escape pauses or goes back.

Each species keeps its original numbered JPEG in Application.persistentDataPath/BirdPhotos. Reset progress permanently removes those twelve numbered files after confirmation.

The birds share a rig, with separate plumage, scale and habitat settings. Edit the Songbird components in the nesting group. The meadow uses serialized matrices in Meadow clusters. Trees, rocks, the lamp and bridge are prefab instances. Adjust the two lights directly in the Hierarchy.

Asset credits and license links are in Assets/Credits.txt. Backups/BeforeRebuild.tgz contains the original project source and settings.

## Time of day

Press T during exploration or choose Daylight or Sunset under Time of Day on the pause screen. The four-second transition uses unscaled time so it continues while paused. The selected mode is stored locally in PlayerPrefs under FeatherTrails.Sunset. A new installation starts in daylight.

The Time of Day object holds TimeOfDayManager. Edit the two lights in the Hierarchy for daylight defaults and the manager for sunset overrides and transition duration. Both sky materials are under Assets/Sky. The runtime clones the daylight material and uses the scene Volume's runtime profile.

Unity 6.6 references used for the lighting setup
- [URP Light component](https://docs.unity.com/en-us/engine/6000.6/manual/lighting-overview/lighting/light-component.md)
- [Ambient light](https://docs.unity.com/en-us/engine/6000.6/manual/lighting-overview/lighting-light-sources/lighting-ambient-light.md)
