# Main menu and level setup

Open `Assets/Scenes/MainMenu.unity` to preview the menu. It is the first scene in Build Settings and currently lists `level_1`, `level_2`, and `level_3`. Play opens Level 1.

To connect a finished level:

1. Open the MainMenu scene and select **Main Menu** in the Hierarchy.
2. In the **Main Menu** component, add an element to **Levels**. Enter a display name and drag the level's `.unity` scene into **Scene**.
3. Save the MainMenu scene. The Inspector adds and enables the assigned level in Build Settings automatically. Keep MainMenu first.

The first available level becomes the Play destination; all available levels appear under Level Select in list order.

The scene picker stores the scene path automatically. No level completion, return-to-menu, or restart behavior is assumed by this menu; those can call `SceneManager.LoadScene("Assets/Scenes/MainMenu.unity")` when the gameplay flow is ready.

## Match the menu to the level design

Select **Main Menu** in the MainMenu scene and expand **Menu Theme** in the Inspector. The starting palette uses a dark background, gray borders, white text, and the orange from the current gravity switch material. When the final level art is ready, set **Background**, **Text**, **Secondary Text And Borders**, **Gravity Accent**, and **Button** to match it. You can also assign **Background Artwork** and a **Font**. **Artwork Opacity**, **Rotation Speed**, and **Float Distance** control the subtle background and gravity mark motion. Save the scene after changing the theme.

The menu uses Orbitron Medium, with an animated line drawing of rotating shapes and falling blocks. Buttons have thin geometric frames and accent marks. `UniversalUIStyle` applies the same font and button frame to Unity UI in every scene, including UI created later. The objective cube's older `OnGUI` prompt is styled separately. The font is in `Assets/Resources`; its SIL Open Font License is in `Assets/Fonts`.
