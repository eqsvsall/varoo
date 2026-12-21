# Frenix Boat

Game speedboat Android: danau luas, speedboat mesin tunggal atau mesin ganda, setir putar 360°.
Dibuat dengan Unity (URP) dan C#. Developed by eqsvsall.

## Unduh

Ambil APK terbaru di tab **Releases**. Pembaruan: cukup pasang APK baru di atas yang lama (tidak perlu uninstall).
Di dalam game ada **Menu → Pengaturan → Periksa pembaruan**.

## Kontrol

- **Setir** (kiri bawah): putar 360°, satu putaran penuh = belok penuh. Dilepas, setir kembali ke tengah.
- **Tuas gas** (kanan): atas = maju, bawah = mundur, tengah = netral.
- **Kamera**: ganti sudut pandang. **Menu**: grafis, waktu (siang/sore/malam), gelombang, jenis perahu, suara.
- Di editor/PC: panah atau WASD.

## Isi

- Danau berradius ± 1,7 km dengan pulau, pantai, hutan, dan pegunungan di tepi.
- Air: gelombang, fresnel, pantulan langit dan matahari, refraksi, buih pantai, jejak perahu.
- Speedboat mesin tunggal dan mesin ganda. Badan perahu menyesuaikan jumlah mesin. Pada versi ganda
  Mesin 1 dan Mesin 2 punya kecepatan puncak berbeda.
- Cipratan air dari tiap mesin (semburan + buih) mengikuti dorongan dan kecepatan.
- Fisika Unity (Rigidbody): daya apung dari gelombang yang sama dengan shader.

## Teknologi

| | |
|---|---|
| Engine | Unity 2022.3 LTS, C# |
| Grafis | URP (HDR, MSAA, bayangan lunak, bloom, ACES), shader HLSL di `Assets/Shaders` |
| Fisika | Unity Physics (Rigidbody, MeshCollider) |
| Audio | Unity Audio (suara prosedural) |
| Target | Android (IL2CPP, ARM64 + ARMv7, min API 24) |
| Build | GitHub Actions + game-ci → GitHub Releases |

Aset dibuat dari kode (`Assets/Editor/FrenixBuild.cs`): aset URP, material, ikon, scene. Menu editor:
**Frenix → Generate Assets**.

## Build dan rilis

Lihat [docs/SETUP.md](docs/SETUP.md): lisensi Unity, keystore, dan cara kerja versi.
