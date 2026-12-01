# TheHouse Backend - Versioning and Container Image Policy

## 1. Source of truth

The immutable Git commit SHA is the source of truth for every U2 backend container image.

A container image MUST correspond to exactly one Git commit.

## 2. GHCR image

Canonical image repository:

ghcr.io/thehouse-team/thehouse-backend

U2 images use this immutable tag format:

sha-<full-git-commit-sha>

Example:

ghcr.io/thehouse-team/thehouse-backend:sha-0123456789abcdef0123456789abcdef01234567

The `latest` tag is not used for U2 deployment.

## 3. Deployment identity

After publication, the workflow records the OCI digest:

sha256:<digest>

Deployments MUST prefer the immutable digest reference:

ghcr.io/thehouse-team/thehouse-backend@sha256:<digest>

The Git tag is useful for human traceability.
The digest is the immutable deployment identity.

## 4. Required OCI metadata

Published images must contain at least:

- org.opencontainers.image.source
- org.opencontainers.image.revision
- org.opencontainers.image.version
- org.opencontainers.image.title

The source label links the package to the GitHub repository.

## 5. Publication and deployment gate (NV-09)

Images are published and deployed only by:

.github/workflows/cd.yml

The workflow:

- runs after the `CI` workflow succeeds on a push to `main`, or manually from `main`
- builds the exact commit validated by CI and pushes `sha-<commit>`
- rescans the published digest with Trivy (Critical/High with a fix block)
- signs the digest with Cosign keyless and attests a CycloneDX SBOM
- verifies the image in an ephemeral environment (smoke tests and OWASP ZAP)
- deploys to Azure Container Apps by digest only after approval in the `production` Environment
- verifies the signature again before deploying and rolls back automatically if the production smoke tests fail

Credentials:

- GHCR: GitHub-provided `GITHUB_TOKEN` (`packages: write` only in the publish job)
- Azure: OIDC federated credential bound to the `production` Environment (no client secret)
- Cosign: keyless (Sigstore), signature identity `https://github.com/thehouse-team/TheHouse-Backend/.github/workflows/cd.yml@refs/heads/main`

No personal access token or long-lived secret is stored in the repository.

The previous manual workflow `u2-ghcr-publish.yml` was retired by NV-09 T08.

Verify an image before using it:

```bash
cosign verify ghcr.io/thehouse-team/thehouse-backend@sha256:<digest>   --certificate-identity https://github.com/thehouse-team/TheHouse-Backend/.github/workflows/cd.yml@refs/heads/main   --certificate-oidc-issuer https://token.actions.githubusercontent.com
```

## 6. Mutability policy

Do not overwrite an existing SHA tag.

Do not use `latest` for infrastructure.

Do not deploy by a mutable convenience tag.

Every Azure deployment must identify:

- Git commit SHA
- GHCR SHA tag
- OCI digest
- GitHub Actions publication run

## 7. Observability version

When deployed, the application should override:

Observability__ServiceVersion=sha-<git-commit-sha>

This allows telemetry to be associated with the exact deployed build.

## 8. Package visibility

The GHCR package is public (verified 2026-11-05 with an anonymous pull token), consistent with the public repository (M-BE-050). Azure Container Apps pulls it without registry credentials.

Public visibility does not relax the digest, signature or approval rules above.

## 9. U2 evidence

For every image accepted for U2 evidence, record:

- repository
- branch
- commit SHA
- CD workflow run ID and approver(s)
- image tag
- image digest
- publication timestamp
- visibility
- signature identity
- deployment revision, when applicable
- previous image (rollback target)

The `cd-summary` job writes this record to the run summary and to the `deployment-record.json` artifact. Records are added to section 11 through a pull request, because the `main` ruleset does not allow direct pushes.

## 10. Terraform rule

Terraform must not depend on `latest`.

The final Container Apps revision must consume an immutable image identity, preferably the OCI digest.

No GHCR credentials may be committed to Git or embedded in the Docker image.

## 11. Deployment log

| Date | Commit | Digest | CD run | Approver(s) | Revision | Result |
| --- | --- | --- | --- | --- | --- | --- |
| 2026-11-05 (before NV-09) | `c6518862788407fe678c1a524ad4d4b764dc6a71` | `sha256:15f196af9c32fc843cf1723b4615f896668b0368b292e1246807ab0d03194775` | manual (`u2-ghcr-publish.yml`) | — | — | Replaced on 2026-11-06 |
| 2026-11-06 | `84c526e` | `sha256:57f3a640…` | [42174853458](https://github.com/thehouse-team/TheHouse-Backend/actions/runs/42174853458) | vicmanujo | — | FAILED before deploy (OIDC subject); production unchanged |
| 2026-11-06 | `ddc552a` | `sha256:33402d6303ec…` | [42178536348](https://github.com/thehouse-team/TheHouse-Backend/actions/runs/42178536348) | vicmanujo | `ca-thehouse-u2--cddc552a-2-1` | Rolled back by a workflow bug (health step); restored `sha256:15f196af…` |
| 2026-11-06 | `d1bbbeacfe1207f4c86736e5ed4bc6abe1fe43b6` | `sha256:caa6f417eef39a75ba5fe180cf082b95b501e0ea1cacdb98f69bddbc92db061e` | [42180858665](https://github.com/thehouse-team/TheHouse-Backend/actions/runs/42180858665) | vicmanujo | `ca-thehouse-u2--cd1bbbea-3-1` | PASS — replaced on 2026-11-06 |
| 2026-11-06 | `55feed2` | `sha256:4af4456d…` | [42192269362](https://github.com/thehouse-team/TheHouse-Backend/actions/runs/42192269362) | vicmanujo | `ca-thehouse-u2--c55feed2-7-1` | PASS — NV-10 (refresh y /users/me) |
| 2026-11-06 | `1c9d73f` | `sha256:246d086a…` | [42193975974](https://github.com/thehouse-team/TheHouse-Backend/actions/runs/42193975974) | vicmanujo | `ca-thehouse-u2--c1c9d73f-8-1` | PASS |
| 2026-11-07 | `0c8b477` | `sha256:506208c5…` | [42348699940](https://github.com/thehouse-team/TheHouse-Backend/actions/runs/42348699940) | vicmanujo | `ca-thehouse-u2--c0c8b477-9-1` | PASS — catálogo regional y `nosniff` |
| 2026-11-07 | `0c8b477` | — | [42349310343](https://github.com/thehouse-team/TheHouse-Backend/actions/runs/42349310343) | IsaiAxel | `ca-thehouse-u2--c0c8b477-10-1` → `rb-10-1` | ROLLED BACK on purpose (NV-09 T13); running `sha256:506208c5…` |
| 2026-11-07 | `32f9ea00d0d03eb676b8dc0e742cdac361c44f4b` | `sha256:27b71e88ecaf7751c64f09a17c7d360f7969632d06b909acd1bb719072918985` | [42354881476](https://github.com/thehouse-team/TheHouse-Backend/actions/runs/42354881476) | vicmanujo | `ca-thehouse-u2--c32f9ea0-13-1` | PASS — PR #15: feat(nv-15,nv-17): favoritos y visitas v1 para Mobile |
| 2026-11-07 | `88599c29e91c934f728d49f744582038298b39b4` | `sha256:660118cf994abac4ffdf325d2790e3fbc7d2f97a1274d74b3edbdaf88c47576a` | [42393781540](https://github.com/thehouse-team/TheHouse-Backend/actions/runs/42393781540) | vicmanujo | `ca-thehouse-u2--c88599c2-16-1` | PASS — PR #18: feat(nv-11): perfil, universidad, preferencias y búsqueda de universidades |
| 2026-11-07 | `13db0e69888b9c7d13edd1d8c49cbb5ff2f8e208` | `sha256:9d55034fa82538cdc18d71a3328ea35cadf688cc42ae64b47cd31f304ca94611` | [42400488050](https://github.com/thehouse-team/TheHouse-Backend/actions/runs/42400488050) | vicmanujo | `ca-thehouse-u2--c13db0e6-19-1` | PASS — PR #21: feat(nv-12): modo arrendador, edificios y cuartos |
| 2026-11-07 | `7310ab0f448c9cd5e4ff0bb5203fde225bced60d` | `sha256:f37ff11f16cd8f2c3345fc7ca6cfd1157ba099d361c971109307dc2abd176a77` | [42403433110](https://github.com/thehouse-team/TheHouse-Backend/actions/runs/42403433110) | vicmanujo | `ca-thehouse-u2--c7310ab0-22-1` | PASS — PR #24: feat(nv-21): verificación de edificios, reportes y moderación |
| 2026-11-07 | `f39aa59fb4fc108a1efe9e5c2c02abaab27a791b` | `sha256:be6ac4f66f444b7463e2e8ab05640029f6df08b865e7b962c00f5bd24f57a050` | [42407348366](https://github.com/thehouse-team/TheHouse-Backend/actions/runs/42407348366) | vicmanujo | `ca-thehouse-u2--cf39aa59-25-1` | PASS — PR #27: feat(nv-14): búsqueda de cuartos, mapa, conteo, detalle y colonias |
| 2026-11-09 | `14f4ff2dc0b4c1aa83867e45d7eb96008e6ab211` | `sha256:8b7261623b69db3efa1e2824f2959e69e814a8b95f93281cb1be95eba65463ba` | [42680553139](https://github.com/thehouse-team/TheHouse-Backend/actions/runs/42680553139) | vicmanujo | `ca-thehouse-u2--c14f4ff2-29-1` | PASS — PR #30: feat(NV-15/NV-17): favoritos y visitas sobre cuartos publicados (1.2.0) |
| 2026-11-10 | `00839f8a6b2c6169295fcbadff975a873029ada0` | `sha256:2948a64f2fe5cdf8ac443a581a2eac7b2b131f50499796aa81be853c871b332b` | [42932081749](https://github.com/thehouse-team/TheHouse-Backend/actions/runs/42932081749) | vicmanujo | `ca-thehouse-u2--c00839f8-35-1` | PASS — PR #36: feat(NV-16): solicitudes de interés, bandejas y chat por consulta incremental |
| 2026-11-12 | `00405b3aa3c0e7fb3681b0b9c7777c2ad1bce934` | `sha256:ae07ab6d1a1086812699d466f189ee6f7cd67749ff36499f78ae3dd8cdec9c61` | [43272131477](https://github.com/thehouse-team/TheHouse-Backend/actions/runs/43272131477) | vicmanujo | `ca-thehouse-u2--c00405b3-38-1` | PASS — PR #40: fix(security): actualizar .NET a 10.0.15 (CVE-2026-114146/114147/114149) |
| 2026-11-12 | `6dcf73da054a00418ae1c728e61a850ec3f1b764` | `sha256:d0a2b641a95c381541bf059d8ba216cf1fe8535f9ea53ae901c6e795b5b56d6c` | [43308222051](https://github.com/thehouse-team/TheHouse-Backend/actions/runs/43308222051) | vicmanujo | `ca-thehouse-u2--c6dcf73d-41-1` | PASS — PR #43: feat(NV-18): cierre de trato con QR, Mi renta y fin de renta (1.1.0) |
| 2026-11-13 | `ebb8deb59468dc2a1313e49e02d47a24d79106d4` | `sha256:11d7f6122ef9e92df0e06838f2127ce64911ae5d29a5ea6231190efba6a26e9c` | [43525078903](https://github.com/thehouse-team/TheHouse-Backend/actions/runs/43525078903) | vicmanujo | `ca-thehouse-u2--cebb8deb-43-1` | PASS — PR #46: feat(NV-20): bandeja de notificaciones (1.1.0) |
| 2026-11-17 | `4f677e24295c3816469e1251a0c57a7c10e0b9ca` | `sha256:31f2ccf1c09ea623c64617ba9e569ca060458e93916ab140a99d5fd3cad4e8c7` | [44179627187](https://github.com/thehouse-team/TheHouse-Backend/actions/runs/44179627187) | vicmanujo | `ca-thehouse-u2--c4f677e2-45-1` | PASS — PR #49: feat(NV-19): reseñas y calificaciones (1.1.0) |
| 2026-11-17 | `011c2ad20e60231941e7c8f3edd2d9ec37e7a404` | `sha256:988c0f5c12d91dee83b5a43865b06cb52a73117480f1d91ca8f9c808fbd0ed03` | [44200967522](https://github.com/thehouse-team/TheHouse-Backend/actions/runs/44200967522) | vicmanujo | `ca-thehouse-u2--c011c2ad-48-1` | PASS — PR #53: feat(NV-13): fotografías y documentos de verificación (1.1.0) |
| 2026-11-17 | `31614c54864d415811a595ea048829db04733eeb` | `sha256:aa1a56f7b8c71e8c18921c8217ad7b012dc691d88430093c2f2ad118bce2bf2f` | [44210636026](https://github.com/thehouse-team/TheHouse-Backend/actions/runs/44210636026) | vicmanujo | `ca-thehouse-u2--c31614c5-51-1` | PASS — PR #56: feat(NV-22): búsqueda de compañero de vivienda (1.1.0) |
| 2026-11-17 | `aeb40ef57c130f81f5cb26b8df2fd2537a8bdee8` | `sha256:b852c1a5ab64f9d94ea7f8eae75f92ec6ba85cdd7574ba3e81a9cc7a7fcaef09` | [44222853524](https://github.com/thehouse-team/TheHouse-Backend/actions/runs/44222853524) | vicmanujo | `ca-thehouse-u2--caeb40ef-54-1` | PASS — PR #59: feat(NV-25): estadísticas del arrendador (1.1.0) |
| 2026-11-18 | `a368c0a4ec1551a107b7d22f7af9f7d491a123a6` | `sha256:d1c1ddc5564f270067ae6e1eb3c2b319a221fab30a886253df4bc7d2c2fcec9d` | [44250910491](https://github.com/thehouse-team/TheHouse-Backend/actions/runs/44250910491) | vicmanujo | `ca-thehouse-u2--ca368c0a-58-1` | PASS — PR #63: feat(NV-10): eliminar cuenta, sesión siempre viva y aviso legal (1.2.0) |
| 2026-11-19 | `7c24535001275c0a19cc4642ef50e263a485d45f` | `sha256:25f6962b83bffa6482ec0f114416c1a406e2365f8ac96a852e8e25dae22f1319` | [44458017269](https://github.com/thehouse-team/TheHouse-Backend/actions/runs/44458017269) | vicmanujo | `ca-thehouse-u2--c7c24535-60-2` | PASS — PR #65: feat(NV-20): notificaciones push con Firebase Cloud Messaging (1.2.0) |
| 2026-11-19 | `d08f8b1d7b96f003a1bd3d6643c6cd62817249dd` | `sha256:dc3cd4004e5051df513418ceb3213adb4bd8676fca5876f3eae2f3dab0c2c04a` | [44467702243](https://github.com/thehouse-team/TheHouse-Backend/actions/runs/44467702243) | vicmanujo | `ca-thehouse-u2--cd08f8b1-62-1` | PASS — PR #67: feat(NV-21): moderación automática antes de guardar con Azure AI Content Safety (1.2.0) |
| 2026-11-19 | `e1259c06e803e65dc73efd7b0b7d19b2d7618641` | `sha256:cfee5338fc1c43f157c75f2789fde3ad7ca659826d753d314cba44f14d1f668e` | [44471075834](https://github.com/thehouse-team/TheHouse-Backend/actions/runs/44471075834) | vicmanujo | `ca-thehouse-u2--ce1259c0-63-1` | PASS — PR #68: fix(NV-21): token con su propio límite, plurales en la lista y umbral 2 en violencia y odio |
| 2026-11-19 | `ea10a4caa8262acb02fd5ec0692d8b654cb6f0ed` | `sha256:520d78db1f1935b11fec906f770aeaf01439bc7602197b57ba5aed1903c014c3` | [44478006535](https://github.com/thehouse-team/TheHouse-Backend/actions/runs/44478006535) | vicmanujo | `ca-thehouse-u2--cea10a4c-64-1` | PASS — PR #69: fix(NV-21): frases de amenaza en la lista tras calibrar Content Safety |
| 2026-11-19 | `d4955247031afeb7911142e5e117d285afd70cd3` | `sha256:a07ec4a8a186089548ccc0965b42e3ae19415ddd3a540a7192fd0d569d472487` | [44629276735](https://github.com/thehouse-team/TheHouse-Backend/actions/runs/44629276735) | IsaiAxel | `ca-thehouse-u2--cd495524-68-1` | PASS — PR #73: feat(NV-03): ciclo de vida de la infraestructura demostrado — T20 y T21 |
| 2026-11-24 | `6ee59bfaba8e06fc60ec759ba2161f69af64a44e` | `sha256:4732550c6f2e7695adce5c76dcbb241d2bce724048e13f91356a38413bb7f5b1` | [45321157942](https://github.com/thehouse-team/TheHouse-Backend/actions/runs/45321157942) | IsaiAxel | `ca-thehouse-u2--c6ee59bf-77-1` | PASS — PR #79: docs: imágenes sin CDN de Azure por costo cero (M-BE-084) |
| 2026-11-24 | `ee57b45349584471a6c3c0cc8c129828bfa8caa3` | `sha256:58fbada593d0f1f8c3b3955d756d1be33f2d4db7074a101151f8b4c0866e9ac3` | [45433879781](https://github.com/thehouse-team/TheHouse-Backend/actions/runs/45433879781) | vicmanujo | `ca-thehouse-u2--cee57b45-79-1` | PASS — PR #83: feat(NV-24): explicaciones de Smart Match con TheHouse-GenAI — 1.2.1, 9 de 11 tasks |
| 2026-11-24 | `2b3c934699a8a07b04fae6268736af9a2177dccc` | `sha256:271cb484182af226843c91ffeb95e504eccf2dc659231c6976b394518850be5b` | [45444012838](https://github.com/thehouse-team/TheHouse-Backend/actions/runs/45444012838) | vicmanujo | `ca-thehouse-u2--c2b3c934-80-1` | PASS — PR #84: fix(NV-24): registrar generated=false de GenAI con el id de la petición |
| 2026-11-24 | `2b2a7f6f6607178a6351908eb444c1b70702e652` | `sha256:446f2ddf1477d5f6322b69f6013c3e31e9ffe46f2b1c8981a1697523a52f90a2` | [45463179217](https://github.com/thehouse-team/TheHouse-Backend/actions/runs/45463179217) | vicmanujo | `ca-thehouse-u2--c2b2a7f6-81-1` | PASS — PR #85: fix(NV-24): la caché de explicaciones distingue si GenAI está encendido |
| 2026-11-25 | `8711fe1feb9517020a55efde6c451e5417a54ade` | `sha256:14255405ce49f5f3583aa5c38ac203eb9df6a3705ed1a77606adf55b5b364131` | [45520901978](https://github.com/thehouse-team/TheHouse-Backend/actions/runs/45520901978) | vicmanujo | `ca-thehouse-u2--c8711fe1-82-1` | PASS — PR #86: fix(NV-09): R17 compara contra el último commit desplegado (M-BE-087) |
| 2026-11-25 | `1b7d2c5396c7787acd1dc05084dd110bc9c45248` | `sha256:27814d2927649b094672d64f173ff239fe1d92c2f49ccb30ff68b62feeb922ae` | [45563240278](https://github.com/thehouse-team/TheHouse-Backend/actions/runs/45563240278) | vicmanujo | `ca-thehouse-u2--c1b7d2c5-88-1` | PASS — PR #91: feat(NV-09): T16 — performance con k6 (cd-extended.yml) |
| 2026-11-25 | `0e58fb807c777c0992d429b12c1d914f033fc8f7` | `sha256:ac11ebdb62780291aa062855011fc26a944212e3aff38a56c14f6fde51b00dda` | [45671471157](https://github.com/thehouse-team/TheHouse-Backend/actions/runs/45671471157) | vicmanujo | `ca-thehouse-u2--c0e58fb8-89-1` | PASS — PR #94: feat(NV-03): T11/T12 — telemetría con Application Insights |
| 2026-11-25 | `05ad85188b0030bb29fa75ba91eb1dfcb770bccf` | `sha256:ab7e22f089fbde25f866590d141be11ced110e66bdf80afccceeea6e38420980` | [45687182712](https://github.com/thehouse-team/TheHouse-Backend/actions/runs/45687182712) | vicmanujo | `ca-thehouse-u2--c05ad851-90-1` | PASS — PR #96: feat(NV-23): T06/T07 — modelo ONNX logreg-1.0.0 de TheHouse-ML |
| 2026-11-26 | `780b7be88258f44a94bf966057eff552a82f35af` | `sha256:6265f41928f7de1d53e5dd03258e17287ddaf644643d9930fd267eb90669ebef` | [45883908575](https://github.com/thehouse-team/TheHouse-Backend/actions/runs/45883908575) | vicmanujo | `ca-thehouse-u2--c780b7be-94-1` | PASS — PR #101: feat(NV-01, NV-03, NV-09): T13 arquitectura, T14 entrega de imagen y T15 RESTler |
| 2026-11-27 | `d13b49a944f9e81924f3c80d774dce81234eb392` | `sha256:3f6aa8c819ee9d1cb278326db59d049b5bd95b05a9b29b59104ba6040177ba16` | [46046907429](https://github.com/thehouse-team/TheHouse-Backend/actions/runs/46046907429) | IsaiAxel | `ca-thehouse-u2--cd13b49a-99-1` | PASS — PR #106: feat(NV-20): 1.3.0 — 6 avisos nuevos (convenio, reseñas, favoritos y reportes) |
| 2026-11-30 | `aaa77f5e3df3b1ab4dec12f47b01f21051b38e50` | `sha256:a411cc423a9a97d2f067d7c2c71e9473e124cbcc5a122365a2bf22d9fa7a38ed` | [46472801676](https://github.com/thehouse-team/TheHouse-Backend/actions/runs/46472801676) | vicmanujo | `ca-thehouse-u2--caaa77f5-100-1` | PASS — PR #108: fix(NV-13): 1.1.1 — las cargas de fotos y documentos no usan el límite global de 64 KiB |
| 2026-11-30 | `d67fe0d1a827700ced623fb022a7883155c0ac1f` | `sha256:7de1b04cb6d34e9967c294ab4e4353ccc26d77c253cddb700c5d952b92213924` | [46524528613](https://github.com/thehouse-team/TheHouse-Backend/actions/runs/46524528613) | vicmanujo | `ca-thehouse-u2--cd67fe0d-103-1` | PASS — PR #110: feat(NV-27): controles de seguridad de nivel fintech (MFA, bitácora encadenada, Key Vault, rotación y monitoreo) |
| 2026-12-01 | `3b50190ab32e2ae40fef756a6035cccfd514ddd5` | `sha256:8667edfc24d97571b54f61dab1ed4f091f27620ff6e689d2389ff4e1a5534fce` | [46564155009](https://github.com/thehouse-team/TheHouse-Backend/actions/runs/46564155009) | vicmanujo | `ca-thehouse-u2--c3b50190-106-1` | PASS — PR #113: fix(NV-13): 1.1.2 — reemplazar un documento de verificación conserva su id (T13) |

Rows from 2026-11-07 onward come from each run's `deployment-record.json` artifact (NV-09 T17, 2026-11-17). Documentation-only merges run `resolve` in `skip` mode and do not appear here (NV-09 T20).
