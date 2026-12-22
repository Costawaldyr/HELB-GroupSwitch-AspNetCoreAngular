# GroupSwitch — Frontend

Interface web GroupSwitch pour les rôles Student et Admin. Cette application utilise Angular 21, des composants autonomes, TypeScript et des services HTTP typés. L’API ASP.NET Core reste responsable de l’authentification, des permissions et des règles métier.

Ce document décrit le frontend observé dans le dépôt. Pour lancer l’ensemble du projet et configurer le backend, consulter le [guide d’installation général](./setup.md). L’index de la [documentation technique](./README.md) répertorie les références API et métier.

## Prérequis

- Node.js et npm, dans une version compatible avec Angular 21.
- API GroupSwitch démarrée et accessible depuis le navigateur.

Les versions npm et dépendances déclarées sont dans [`package.json`](../frontend/package.json) et [`package-lock.json`](../frontend/package-lock.json).

## Installation et lancement

Depuis le dossier `frontend/` :

```bash
npm install
npm start
```

Le serveur Angular écoute normalement sur `http://localhost:4200/`. Pour démarrer les appels API et SignalR en développement, lancer également le backend selon le [guide d’installation](./setup.md).

L’URL API est actuellement définie en dur dans `src/app/core/api-config.ts` (`http://localhost:5254`). Pour utiliser un autre hôte, mettre à jour cette configuration et veiller à autoriser l’origine du frontend dans la configuration CORS du backend. Aucun mécanisme Angular d’environnement par déploiement n’est actuellement déclaré.

## Scripts disponibles

Depuis `frontend/` :

| Commande        | Fonction                                                              |
| --------------- | --------------------------------------------------------------------- |
| `npm start`     | Lance le serveur de développement Angular.                            |
| `npm run build` | Compile l’application avec la configuration de production par défaut. |
| `npm run watch` | Recompile en continu avec la configuration de développement.          |
| `npm test`      | Exécute les tests unitaires avec le builder Angular et Vitest.        |

Le dossier de sortie `dist/` est généré par le build. Le dépôt ne déclare pas de script de tests end-to-end.

## Fonctionnalités de l’interface

Les routes configurées dans `src/app/app.routes.ts` couvrent notamment :

- **Étudiant** : tableau de bord, affectations personnelles, demandes, création de demande et consultation de l’horaire.
- **Administration** : gestion des étudiants, groupes et blocs, affectations, demandes et cycles d’échange, imports CSV, journal d’import, exports CSV/PDF, catégories virtuelles et comptes.
- **Planning** : pages Hyperplanning et consultation des horaires.

Les pages nécessitant le rôle Admin utilisent le guard Angular correspondant pour l’expérience de navigation. Ces guards ne constituent pas une mesure de sécurité : l’API doit toujours appliquer ses propres règles d’autorisation et de propriété des données.

## Organisation du code

Le code applicatif se trouve dans `src/app/` :

- `core/` — configuration API, authentification, guards, intercepteur HTTP, état de synchronisation et SignalR.
- `features/` — pages et services par domaine fonctionnel (étudiants, groupes, demandes, imports, exports, etc.).
- `layouts/` — structures de navigation pour l’authentification et l’application principale.
- `shared/` — composants réutilisables.

Les routes sont définies dans `src/app/app.routes.ts`; les fournisseurs globaux, le routeur et l’intercepteur HTTP sont configurés dans `src/app/app.config.ts`.

## Authentification et mises à jour temps réel

Le frontend envoie les requêtes à l’API au moyen de `HttpClient`. L’intercepteur ajoute le jeton aux requêtes API protégées; la session est conservée dans `sessionStorage` par le service d’authentification. Le backend reste l’autorité et doit vérifier chaque requête, même si une page est protégée par un guard côté navigateur.

Le service temps réel se connecte au hub SignalR `/hubs/notifications` sur la même base API afin de recevoir les événements et synchroniser l’interface. L’état d’une opération doit toujours être confirmé par l’API, pas déduit uniquement d’un événement client.

## Tests et build

```bash
npm test
npm run build
```

Les tests existants sont des tests unitaires frontend; ils ne remplacent ni les tests API/sécurité ni une vérification d’intégration avec le backend. Pour les commandes de vérification du dépôt entier, voir le [guide d’installation](./setup.md) et la [documentation technique](./README.md).

## Ressources Angular

- [Documentation Angular](https://angular.dev/)
- [Angular CLI](https://angular.dev/tools/cli)
- [Vitest](https://vitest.dev/)
