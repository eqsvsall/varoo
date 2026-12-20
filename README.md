# RANU Speedboat — APK via GitHub Actions

1. Buat repo baru di GitHub, upload **semua isi folder ini** (termasuk folder `.github`).
2. Buka tab **Actions** → workflow **Build APK** → **Run workflow** (atau cukup push ke `main`).
3. Tunggu ±5–8 menit, lalu download artifact **ranu-speedboat-apk** → `app-debug.apk`.
4. Kirim ke HP, install (izinkan "install dari sumber tidak dikenal").

Game-nya ada di `www/index.html` (satu file, jalan offline). Ubah file itu lalu push lagi untuk build ulang.
Ini APK debug. Untuk rilis Play Store perlu tanda tangan (keystore) tersendiri.
