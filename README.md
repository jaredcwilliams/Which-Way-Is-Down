# Which Way Is Down

*Which Way Is Down* is a 3D puzzle platformer built in Unity. Rotate the room to change which surfaces act as the floor, navigate platforms across three levels, activate every objective switch, and reach the exit.

## How to Play

- **WASD:** Move
- **Mouse:** Look around
- **Space:** Jump
- **G:** Rotate the room 90 degrees and change gravity
- **E:** Activate a nearby objective switch
- **Escape:** Open or close the pause menu

Objective switches start red and turn green when activated. The objective counter shows progress through the current level. The exit remains locked until every switch in that level is active. The pause menu offers resume, main menu, and audio controls. Completing the third level displays the game completion screen.

## Changes from the Initial Game Design

### Level Layout and Design

The original plan called for individual closed rooms. The game now has three levels, each with multiple interconnected rooms. Each level grows more complex; the third has two floors. Platforms of different shapes and sizes appear on floors, walls, ceilings, and in the air to make navigation and gravity rotation more interesting.

### Gravity Mechanic

The original plan used physical gravity switches that the player would reach and interact with to rotate a room. The main control is now **G**, which rotates the room by 90 degrees from anywhere in the level.

### Gameplay Objectives

The original plan required one specific objective switch to unlock an exit. Each level now has multiple switches: **4 in level 1, 11 in level 2, and 16 in level 3**. Press **E** near a red switch to activate it and turn it green. The player must activate every switch before reaching the black exit door to complete the level.

### Player and Animation

The planned slender white character was replaced by a gas mask character. The character has idle, running, jumping, falling, landing impact, and getting up animations.

### Visual Style

The planned black and white style became an industrial environment with wall and platform textures, additional colors, lighting, and yellow and black hazard stripes. The rooms and platforms retain their geometric structure.

### User Interface and Audio

The game has a main menu, an objective counter, a pause menu with resume, main menu, and audio controls, and a level completion screen. Sound effects cover footsteps, jumping, hard landing, gravity rotation, objective activation, menu interaction, and level completion.

## Team Roles

### Ana Kopadze — Level Layout and Gameplay Design

- Create the layouts of all three levels and their room connections.
- Build floors, walls, ceilings, platforms, and obstacles.
- Make each level progressively more challenging.
- Create and place interactive objective switches and exit doors.

### Guga Tchaturia — Player Movement, Camera, Animation, and Level Progression

- Implement movement, jumping, and the third person camera.
- Add the gas mask character model and animations.
- Fix gravity related movement, falling, and landing issues.
- Track objective switches and gate each level's exit until all are active.

### Jared Williams — Repository Management, Integration, Audio, and Lighting

- Manage the Git repository and README.
- Test and merge branches and integrate the game's parts.
- Add audio assets and lighting.
- Prepare the game demonstration and presentation.

### Andria Utiashvili — Environment Art and Visual Design

- Design the environments and their consistent visual style.
- Add wall, floor, ceiling, and platform textures.
- Add materials, colors, and industrial visual elements.

### Malkhaz Goderdzishvili — User Interface and Menus

- Create the main menu and connect it to gameplay.
