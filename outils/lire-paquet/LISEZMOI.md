# Lire un paquet de cartes du jeu, hors du jeu (lecture seule)

Les sources finissent par `.txt` pour ne pas être compilées avec le mod. Les copier ailleurs sans ce suffixe, puis `dotnet build`.

`dotnet paquet.dll <...\StreamingAssets\aa\Steam\StandaloneWindows\initialmaps_assets_all.bundle> <champ> [noms...]`

- `<champ>` : nom d'un champ propre au script cherché (`cameraOrthographicSize` pour les jumelles) ; écrit ses valeurs et tous ses objets. `LIMITES` : objets solides de The Fungle.
- `[noms...]` : objets dont le nom contient ce texte, avec leur position cumulée (rotations ignorées).
