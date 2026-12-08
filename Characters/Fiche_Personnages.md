# The Echoes Below — Fiche des personnages et créatures

Fiche de préparation pour le mois d'abonnement Meshy Pro (1 000 crédits + 300 crédits agent).
Les descriptions (« prompt ») sont en anglais : Meshy les comprend mieux. Elles sont prêtes à coller.

## Méthode commune (pour tous les personnages Meshy)

1. **Image de référence en T-pose** (≈ 12 crédits, via l'agent) : vérifier avant la 3D que les bras sont
   à l'horizontale, les mains ouvertes et vides, rien ne touche le corps, le personnage est entier et de face.
2. **Modèle 3D texturé** : Meshy 7.5, PBR, texture 4096, résolution Standard, *Low-Poly* décoché (30 crédits).
   Utiliser d'abord les essais gratuits (« Free Retry ») si les mains ou le visage sont ratés.
3. **Réduction** à **25 000 faces** (5 crédits). Si les doigts se recollent : 35 000.
4. **Squelette** (« Rig character », 5 crédits), à la taille indiquée dans la fiche.
5. **Téléchargement** : FBX, squelette **Mixamo**, « Personnage riggé » activé, « Avec la peau », 30 images/s.
6. **Animations** : sur **mixamo.com** (gratuit), pas sur Meshy. Le squelette Mixamo les accepte toutes.
   Télécharger chaque animation en FBX « Without Skin », 30 images/s.
7. Déposer les fichiers dans le dossier indiqué, puis me prévenir : je fais l'import Unity (Humanoid,
   échelle, matériaux, contrôleur d'animation, branchement sur l'IA).

Fin de chaque prompt, à garder telle quelle :
`standing in a strict T-pose, arms straight out horizontally, open empty hands with fingers spread, nothing touching the body, full body front view, realistic proportions, realistic game character`

**Coût moyen : ≈ 52 crédits par personnage** (image 12 + 3D 30 + réduction 5 + squelette 5).
Une **variante** d'un personnage existant (autres vêtements, autres couleurs) : retexture, ≈ 10 crédits.

---

## A. Personnages humains (Meshy)

| # | Personnage | Où | Taille | Priorité | Dossier |
|---|---|---|---|---|---|
| 1 | Surveillant « bûcheron » (à refaire en T-pose) | Résidence | 1,80 m | 1 | `Assets/Models/Characters/Concierge` |
| 2 | Claire, responsable de l'accueil, présente le jour (**faite et intégrée**) | Accueil | 1,68 m | 1 | `Assets/Models/Characters/Responsable` |
| 3 | Étudiante — T. Morel (disparue, ch. 112) | Résidence, sous-sols | 1,65 m | 1 | `Assets/Models/Characters/Etudiants` |
| 4 | Étudiant — S. Benali (disparu, ch. 204) | Résidence, grottes | 1,78 m | 1 | `Assets/Models/Characters/Etudiants` |
| 5 | Étudiant — R. Lefèvre (disparu, ch. 318, auteur du carnet) | Résidence, -3 | 1,75 m | 1 | `Assets/Models/Characters/Etudiants` |
| 6 | Étudiante — anonyme (vie de la résidence) | Résidence, parc | 1,62 m | 2 | `Assets/Models/Characters/Etudiants` |
| 7 | ~~Réceptionniste~~ (rôle tenu par Claire) | — | — | — | — |
| 8 | Chercheur du labo (blouse) | -8 labo | 1,76 m | 2 | `Assets/Models/Characters/Labo` |
| 9 | Directeur du projet ÉCHO | -8 labo | 1,82 m | 2 | `Assets/Models/Characters/Labo` |
| 10 | Soldat du bunker 8 | -8 bunker | 1,80 m | 3 | `Assets/Models/Characters/Bunker` |
| 11 | Égoutier | -8,5 drains | 1,74 m | 3 | `Assets/Models/Characters/Bunker` |
| 12 | Cadreur (équipe de tournage) | Plateau, sous-sol 0 | 1,78 m | 3 | `Assets/Models/Characters/Tournage` |
| 13 | Réalisateur (équipe de tournage) | Plateau, sous-sol 0 | 1,72 m | 3 | `Assets/Models/Characters/Tournage` |
| 14 | Membre de l'expédition 3 — Dupont (optionnel) | -9, campement | 1,77 m | 3 | `Assets/Models/Characters/Expedition` |

### Prompts

**1. Surveillant « bûcheron »** (joindre `Concierge/Concierge_Ref.png` comme référence du visage et de la tenue)
> Old man, residence caretaker with a rugged lumberjack look, long white beard and grey hair, black knit beanie, red and black plaid flannel shirt with rolled sleeves, worn brown leather vest, leather belt, wristwatch, worn brown canvas work trousers, brown leather work boots, *(fin commune)*

**2. Claire** — faite : importée dans Unity, debout derrière le comptoir de l'accueil le jour.

**3. T. Morel** (étudiante disparue)
> Young French university student woman about 20 years old, dark wavy hair in a loose ponytail, oversized grey hoodie with sleeves pushed up, black leggings, worn white sneakers, small silver earrings, tired eyes, *(fin commune)*

**4. S. Benali** (étudiant disparu)
> Young French university student man about 21 years old, short black curly hair, light stubble, dark green bomber jacket over a black t-shirt, dark blue jeans, white and grey running shoes, *(fin commune)*

**5. R. Lefèvre** (étudiant disparu, l'explorateur du carnet)
> Young French university student man about 22 years old, messy light brown hair, thin round glasses, beige canvas jacket with many pockets, grey sweater, brown cargo trousers, dusty hiking boots, a small head torch strap around the neck, *(fin commune)*

**6. Étudiante anonyme**
> Young university student woman about 19 years old, short bob haircut dyed dark red, oversized cream knit sweater, plaid mini skirt over black tights, black ankle boots, *(fin commune)*

**7. Réceptionniste**
> Middle-aged woman about 50 years old, short grey-blonde hair, reading glasses on a chain, navy blue cardigan over a white blouse, grey straight trousers, black flat shoes, staff badge clipped to the cardigan, *(fin commune)*

**8. Chercheur du labo**
> Male scientist about 35 years old, short dark hair, clean shaven, long white lab coat worn open, light blue shirt with dark tie, grey trousers, black shoes, laboratory ID badge on the coat pocket, *(fin commune)*

**9. Directeur du projet ÉCHO**
> Stern man about 60 years old, slicked back silver hair, thin grey moustache, cold expression, dark charcoal three-piece suit, white shirt, dark red tie, long white lab coat over the suit, polished black shoes, *(fin commune)*

**10. Soldat du bunker 8**
> Cold war era French soldier about 30 years old, short cropped hair, olive green military field uniform, webbing belt with pouches, olive steel helmet, black combat boots, no weapon, *(fin commune)*

**11. Égoutier**
> Sewer maintenance worker about 45 years old, unshaven, dirty orange high-visibility overalls over a grey sweater, yellow rubber boots, white safety helmet with headlamp, thick work gloves hanging from the belt, *(fin commune)*

**12. Cadreur**
> Film crew camera operator man about 35 years old, backwards black cap, black t-shirt with a lanyard and radio earpiece, black cargo trousers, black sneakers, utility belt with gaffer tape, *(fin commune)*

**13. Réalisateur**
> Film director man about 50 years old, unkempt grey hair, short beard, dark round glasses, beige trench coat over a black turtleneck, dark trousers, brown shoes, *(fin commune)*

**14. Dupont, expédition 3** (optionnel)
> Cave expedition member man about 40 years old, red caving jumpsuit covered in mud, yellow climbing helmet with headlamp, climbing harness, rubber boots, *(fin commune)*

### Animations Mixamo pour les humains (gratuites)

| Rôle | Animations à télécharger |
|---|---|
| (déjà dans `Animations`) | Idle, Walking, Running, Looking Around, Talking |
| Tous | Idle, Walking, Running, Looking Around |
| Surveillants | Talking, Pointing, Sitting Idle (chaise du poste) — Patrolling Idle n'existe pas sur Mixamo |
| Étudiants | Sitting Idle, Texting While Standing, Talking, Scared / Terrified |
| Labo, bunker | Typing, Writing, Dying (pour les cadavres) |
| Tournage | Talking, Pointing, Clapping |

---

## B. Créatures humanoïdes (Meshy)

Squelette humain, donc même méthode que les humains. Le malaise vient des animations
(trop lentes, saccadées, à quatre pattes) et des proportions.

| # | Créature | Où | Taille | Priorité | Dossier |
|---|---|---|---|---|---|
| 15 | Skinwalker (imite les voix, connaît les prénoms) | -1 et plus bas | 2,10 m | 1 | `Assets/Models/Characters/Creatures` |
| 16 | Sujet 7 (évadé de la quarantaine) | Drains, labo, -9 | 1,70 m | 1 | `Assets/Models/Characters/Creatures` |
| 17 | Silhouette immobile (archives) | Archives, couloirs | 2,00 m | 2 | `Assets/Models/Characters/Creatures` |

**15. Skinwalker**
> Horror creature, extremely tall and emaciated humanoid, pale grey stretched skin, limbs slightly too long, long thin fingers, elongated neck, hollow dark eye sockets, wide mouth with too many teeth, patches of torn human clothing (a ripped student hoodie) hanging from its body, *(fin commune)*

**16. Sujet 7**
> Gaunt young man escaped from a medical quarantine, shaved head with surgical scars, sunken eyes, pale dirty skin, torn hospital gown covered in mud and dried blood, bandaged wrists, bare feet with broken nails, *(fin commune)*

**17. Silhouette immobile**
> Faceless tall humanoid figure, smooth featureless head, very thin body wrapped in a long black coat, matte black skin, long arms, *(fin commune)*

### Animations Mixamo pour les créatures

| Créature | Animations |
|---|---|
| Skinwalker | Zombie Idle, Mutant Walking, Crawl (à quatre pattes), Zombie Scream, Zombie Attack |
| Sujet 7 | Crouched Walking, Injured Walk, Scared, Crawling |
| Silhouette | Idle (ralentie dans le jeu), Walking (ralentie) |

---

## C. Créatures non humaines (modèles existants, sans crédits Meshy)

À chercher sur l'**Asset Store d'Unity** (gratuit ou peu cher) ou **Sketchfab** (licence **CC0** ou **CC-BY**,
auteur à créditer). Il faut des modèles **déjà animés** : leur squelette ne peut pas se générer.
Comme les autres packs, ils ne seront pas commités dans le dépôt.

| # | Créature | Où | Animations nécessaires | Mots-clés de recherche |
|---|---|---|---|---|
| 18 | Araignées (des toiles) | Conduit, -2, grottes | marche, attente, attaque | « spider animated », « giant spider » |
| 19 | Rampant des grottes | Grottes, rivière, lac | ramper, attente, attaque | « cave crawler », « creature crawling animated » |
| 20 | Rats | Sous-sols, drains | course, attente | « rat animated » |
| 21 | Entité principale (le cœur, -9) | -9, réseau organique | battement, respiration | Fait directement dans Unity (masse organique qui pulse), pas de modèle à acheter |

---

## Budget estimé (abonnement Pro)

| Lot | Personnages | Crédits |
|---|---|---|
| Priorité 1 | Bûcheron (refait), Morel, Benali, Lefèvre, Skinwalker, Sujet 7 | ≈ 310 |
| Priorité 2 | Étudiante anonyme, Chercheur, Directeur, Silhouette | ≈ 210 |
| Priorité 3 | Soldat, Égoutier, Cadreur, Réalisateur, Dupont | ≈ 260 |
| Claire | (faite) | 0 |
| Variantes d'étudiants | 4 retextures | ≈ 40 |
| **Total** | **15 personnages + 4 variantes** | **≈ 820 sur 1 000** |

La marge restante (≈ 180 crédits) sert aux essais ratés payants. Faire les lots dans l'ordre :
si les crédits manquent, ce sont les personnages de priorité 3 qui sautent.

**Rappels** : vérifier dans les conditions Meshy que l'abonnement autorise un usage commercial ;
résilier avant le renouvellement (le tarif à 11 € ne vaut que le premier mois).
