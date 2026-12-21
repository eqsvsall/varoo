# Setup Frenix Boat (sekali saja)

Build jalan otomatis di GitHub Actions dan hasilnya muncul di **Releases**. Supaya itu jalan, ada dua hal
yang harus kamu isi sendiri sebagai *secret* repo: lisensi Unity dan keystore Android.

Tempat mengisi: repo → **Settings → Secrets and variables → Actions → New repository secret**.

---

## 1. Lisensi Unity

Unity tidak bisa dibuild di server tanpa lisensi. Lisensi **Personal** gratis, tapi caranya untuk CI
berubah-ubah.

> Catatan jujur: sejak 2023 Unity menghentikan aktivasi manual (file `.alf`) untuk Personal, dan saya tidak
> bisa memverifikasi prosedur terbarunya dari sini. Cek halaman resmi game-ci dulu:
> <https://game.ci/docs/github/activation>. Itu rujukan yang selalu diperbarui.

Secret yang dibaca workflow (salah satu pola):

| Pola | Secret |
|---|---|
| Lisensi berkas (`.ulf`) | `UNITY_LICENSE` (isi berkas) |
| Akun | `UNITY_EMAIL` + `UNITY_PASSWORD` (dan `UNITY_LICENSE` bila diminta game-ci) |

Cara yang paling sering berhasil untuk Personal: pasang **Unity Hub** di PC, login, aktifkan lisensi
Personal, lalu salin isi berkas `Unity_lic.ulf` (Windows: `C:\ProgramData\Unity\Unity_lic.ulf`,
macOS: `/Library/Application Support/Unity/Unity_lic.ulf`, Linux: `~/.local/share/unity3d/Unity/Unity_lic.ulf`)
ke secret `UNITY_LICENSE`. Kalau game-ci minta hal lain, ikuti halaman di atas.

**Kalau CI menolak lisensi Personal**, ada jalan cadangan yang pasti jalan: build di PC sendiri
(bagian 5) lalu unggah APK ke Releases dengan `gh release create`.

---

## 2. Keystore Android (wajib untuk "update tanpa hapus APK lama")

Android hanya mau menimpa aplikasi lama kalau APK baru **ditandatangani kunci yang sama** dan
`versionCode`-nya **lebih besar**. Workflow sudah menaikkan `versionCode` otomatis di setiap build;
kuncinya kamu buat sekali:

```bash
keytool -genkeypair -v -keystore frenix.keystore -alias frenix \
        -keyalg RSA -keysize 2048 -validity 10000
```

Pakai satu kata sandi yang sama untuk keystore dan key (default `keytool` modern). Lalu ubah jadi base64:

```bash
# Linux
base64 -w0 frenix.keystore
# macOS
base64 -i frenix.keystore
# Windows PowerShell
[Convert]::ToBase64String([IO.File]::ReadAllBytes("frenix.keystore"))
```

Isi empat secret:

| Secret | Isi |
|---|---|
| `ANDROID_KEYSTORE_BASE64` | hasil base64 di atas |
| `ANDROID_KEYSTORE_PASS` | kata sandi keystore |
| `ANDROID_KEY_ALIAS` | `frenix` |
| `ANDROID_KEY_PASS` | kata sandi key (sama dengan di atas) |

**Simpan `frenix.keystore` di tempat aman (cadangkan!).** Kalau hilang, semua pemain harus uninstall
sekali sebelum bisa memasang versi berikutnya. Jangan pernah commit berkas ini (sudah ada di `.gitignore`).

---

## 3. Cara kerja versi dan update

- `VERSION` berisi `mayor.minor` (sekarang `1.0`). Naikkan manual untuk rilis besar (mis. `1.1`).
- Tiap build workflow menempelkan nomor run: versi `1.0.7`, `versionCode 7`. Selalu naik, tidak perlu diurus.
- Setiap build membuat **tag + release** `v1.0.7` berisi `FrenixBoat-v1.0.7.apk`.
- Di game: **Menu → Pengaturan → Periksa pembaruan**. Kalau ada rilis lebih baru, tombolnya berubah menjadi
  "Perbarui ke v…" dan membuka unduhan APK. Android memasangnya sebagai pembaruan (data tetap), tanpa
  uninstall, selama kuncinya sama.
- Pertama kali, Android akan meminta izin "pasang dari sumber ini" untuk browser yang dipakai mengunduh.

Package ID: `com.frenix.boat`. Ini aplikasi baru, terpisah dari Ranu/varoo lama (id berbeda), jadi tidak
menimpa yang lama. Dari sini ke depan, semua update menimpa satu sama lain.

---

## 4. Menjalankan build

- Merge branch ini ke `main` → build jalan otomatis.
- Atau: tab **Actions → Build Frenix Boat (Android) → Run workflow**.
- Log ada di tab Actions. Kalau gagal, bagian yang paling berguna biasanya langkah "Build APK".

---

## 5. Build di PC sendiri (cadangan)

Butuh Unity 2022.3.62f1 + modul Android (Unity Hub), lalu:

```bash
Unity -batchmode -nographics -quit -projectPath . -buildTarget Android \
      -executeMethod FrenixBuild.BuildAndroid \
      -customBuildPath ./build/Android -frenixVersion 1.0.1 -frenixCode 1 -logFile -
```

Untuk tanda tangan rilis, buat `signing/signing.json` (di `.gitignore`):

```json
{ "keystore": "/jalur/lengkap/frenix.keystore", "storePass": "...", "alias": "frenix", "keyPass": "..." }
```

Unggah ke Releases: `gh release create v1.0.1 build/Android/FrenixBoat.apk --title "Frenix Boat v1.0.1"`.

---

## 6. Pilihan audio

Game memakai **Unity Audio** (suara mesin dan air dibuat prosedural, tanpa berkas audio).
Alasannya: tanpa SDK tambahan, build CI sederhana, dan untuk suara mesin yang pitch-nya mengikuti rpm
itu sudah cukup. **FMOD** layak dipertimbangkan kalau nanti ada musik adaptif, banyak lapisan suara, atau
sound designer terpisah. Itu butuh proyek FMOD Studio dan paket integrasi Unity yang diunduh dari fmod.com
(lisensi gratis untuk proyek berpendapatan kecil, cek syarat terbarunya di sana).
