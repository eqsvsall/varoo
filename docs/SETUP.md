# Setup Frenix Boat (sekali saja)

Build jalan otomatis di GitHub Actions dan hasilnya muncul di **Releases**. Supaya itu jalan, ada dua hal
yang harus kamu isi sendiri sebagai *secret* repo: lisensi Unity dan keystore Android.

Tempat mengisi: repo → **Settings → Secrets and variables → Actions → New repository secret**.

---

## 1. Lisensi Unity

Unity tidak bisa dibuild di server tanpa lisensi. Lisensi **Personal** gratis. Langkah di bawah mengikuti
halaman resmi game-ci (<https://game.ci/docs/github/activation/>), yang bisa berubah, jadi cek ulang kalau gagal.

1. Pasang **Unity Hub** di PC/laptop dan login dengan akun Unity yang akan dipakai CI.
2. Unity Hub → **Preferences → Licenses → Add → Get a free personal license**.
3. Cari berkas `Unity_lic.ulf` (folder bisa tersembunyi):
   - Windows: `C:\ProgramData\Unity\Unity_lic.ulf`
   - macOS: `/Library/Application Support/Unity/Unity_lic.ulf`
   - Linux: `~/.local/share/unity3d/Unity/Unity_lic.ulf`

   Catatan dari game-ci: kadang lisensi tampil di Hub tapi berkas `.ulf` tidak terbentuk. Kalau begitu, tanya di Discord GameCI.
4. Buat tiga secret di repo:

   | Secret | Isi |
   |---|---|
   | `UNITY_LICENSE` | seluruh isi berkas `Unity_lic.ulf` |
   | `UNITY_EMAIL` | email akun Unity |
   | `UNITY_PASSWORD` | kata sandi akun Unity |

5. Setelah menyalin `.ulf`, **sign out dari Unity Hub**. Itu cara Unity mengembalikan seat Personal,
   supaya laptopmu tidak menahan lisensinya dan CI tidak diblokir.

Tidak punya PC untuk Unity Hub? Build lokal (bagian 5) juga butuh Unity, jadi dua-duanya perlu satu
komputer sekali saja untuk mengambil lisensi.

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
