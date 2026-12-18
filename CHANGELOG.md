# Changelog

All notable changes to this project will be documented in this file.

## [1.3.0] - 2026-12-18

### Added
- Display stats on enemy & player entity in game
- By right-clicking to view enemy maps, the player can understand enemy strategies
- The level selection system is organized in groups of 10
- Chapters 2 through 5 are available 
- Add a boss to Level 10
- Add the Dwarf Deck along with its Capacity and Passif
- Add the Nature Deck along with its Capacity and Passif
- Correcting the settings

## Fixed
- Fixed the issue where the save was lost when returning to the menu
- Graphicals settings


## [1.2.0] - 2026-11-12

### Added
- new UI map
- 21 levels available
- new UI menu
- new UI win / lose


## [1.1.0] - 2026-11-12

### Added
- new UI settings
- new UI menu
- new UI Level selection
- new UI game, mana bar
- new UI shop


## [1.0.0] - 2026-11-07

### Added
- New UI Menu
- New music menu
- New UI Level selection
- New UI shop
- New 3D model for Keronas deck
- Shop in tuto

### Fixed
- New save data system


## HOTFIX [0.1.8] - 2026-09-09

### Fixed
- tuto: zoom card
- tuto: player has to place entity before start game


## HOTFIX [0.1.7-alpha] - 2026-07-14

### Fixed
- the level 2 story didn't load
- load shader colorblind for build
- change camera transparency for build


## [0.1.6-alpha] - 2026-07-14
### Added
- Accessibility: Color blind mode
- Accessibility: Change text size
- map change for each level

### Fixed
- lock level until the player finish the one before
- drag and drop on the map, other than the tile or red tile
- when a level end, the next level couldn't load the chapter
- tree in front of the camera is now blur
- activate map generation with GPU
- settings: change window size & graphic quality


## [0.1.5-alpha] - 2026-07-11
### Added
- Player can now choose his deck
- save player data and remove then in settings window
- number of card remaining in the deck
- add color for the next level
- if the player hasn't selected a deck when starting a level, a window will force the player to choose one.
- update README
- to unlock decks, the player must complete levels
- story: chapter 1-1 & image for Keronas & background

### Fixed
- Each click on the deck remove a card even if the handslot is full
- Game freeze when you start a fight without any player units
- attackRange now depend on the chess tile size
- tutorial is now the level 1
- when an entity fails to spawn, we continue the spawn iteration instead of stopping it
- the card in the deck in the tutorial level is now define and not randomn
- capacity, passif and effect are now the same as the card


## [0.1.4-alpha] - 2026-06-07
### Added
- story system with json file
- log system with UI button
- HP bar with different color for the player and enemy
- new level & level is now handle with a json file
- spawn algo for enemy, with different strategy
- use of json for the level generation
- The level finish are in green

### Fixed
- settings menu: sound now can be modified
- you can not Drag and Drop units when the game is running
- deathzone error message
- gameManager is now a DontDestroyOnLoad & handle the whole game, menu & story
- gameLoop now handle only the game
- position of entity when you Drag and Drop
- change 3D model Cavalier to humainModel
- entity dispawn when you restart a game


## [0.1.3-alpha] - 2026-05-27
### Added
- Drag and Drop units
- Chess board hover color
- New decks with new 3D models
- Win and Loose condition

### Fixed
- Units navigation (without NavMesh)
- Entity body block
- Entity push each other into the void


## [0.1.2-alpha] - 2026-03-16
### Added
- Basic combat system
- HP bars
- Basic entity model
- Menu with settings
- Free camera
- Level selector with one level playable
- right click to remove entity from the board
