# RANU 7 · Android OpenGL ES

Port Android Java dengan GLSurfaceView, OpenGL ES 3.0, shader GLSL ES dan antarmuka Canvas Android. ID aplikasi id.ranu.nativegl. Mendukung Android 8.0 ke atas dengan OpenGL ES 3.0. Dapat dipasang berdampingan dengan Ranu 6. Penyimpanan dan sesi multiplayer terpisah dari versi lama.

## Bermain

- Geser area danau untuk memutar kamera. Ikon kamera berganti antara lima posisi termasuk kamera bawah air. Tur sinematik menggerakkan perahu dan kamera. Tombol pojok kanan atas menyembunyikan tampilan, ketuk lagi untuk menampilkan.
- Ketuk ikon pengaturan di antara nada musik dan tombol tampilan. Danau mengatur waktu, cuaca dan kualitas. Pilih Ringan pada perangkat yang kesulitan menjalankan tampilan penuh. Kontrol memilih tombol, joystick, atau setir. Dengan joystick, tarik ke atas untuk maju dan ke samping untuk berbelok. Dengan setir, tahan gas di kanan dan geser roda di kiri.
- Perlambat kapal lalu pilih Mancing. Pancing mengikuti arah kapal, melempar kembali secara otomatis dan berhenti saat digas. Hentikan dulu untuk meningkatkan joran dari Aktivitas. Ikan dan level disimpan di perangkat saat aplikasi dijeda.
- Pilih berkas audio lokal melalui Aktivitas atau ikon musik. Pemutar Android mengulang lagu, menjeda saat aplikasi ditinggalkan dan melepas audio saat sesi ditutup. Pilihan lagu tidak disimpan lintas sesi.
- Di Teman, atur nama. Host menekan Buat sesi, lalu bagikan IPv4 lokal yang tampil. Teman memasukkan IP host dalam sesi Wi-Fi/hotspot yang sama. Gunakan versi 7 pada semua perangkat dan jaringan tepercaya dengan komunikasi antarperangkat dan UDP 17837 diizinkan. Mendukung host dan tujuh klien. Nama dan ID enam digit muncul sampai jarak horizontal 30 m. Kompas menampilkan arah relatif L/R beserta jarak. Tidak tersedia Bluetooth langsung.

## Build GitHub Actions

Ekstrak ke akar repositori termasuk .github/workflows/android.yml. Push ke main atau pilih Actions > Ranu Native Android > Run workflow. Unduh artefak Ranu-Native-N. Nomor versionCode CI adalah 100 + nomor run. Runner Ubuntu memakai JDK 17 dan Android SDK 35. Tidak membutuhkan engine, Gradle, NDK, npm maupun editor 3D.

Build lokal dari akar proyek menggunakan bash build.sh pada Linux dengan ANDROID_HOME, JDK 17, SDK Platform 35, Build Tools 35.0.0, zip, openssl, sha256sum dan Python 3. Hasil ada di dist/Ranu-7.apk dan dist/SHA256SUMS. Skrip memeriksa tanda tangan, alignment dan isi paket.

Tanpa secret, build memakai kunci pengujian sementara yang berbeda setiap run. Untuk memperbarui instalasi pengujian ini dengan APK bertanda tangan lain, hapus instalasi Ranu 7 lama terlebih dahulu. Penghapusan menghilangkan data simpanannya. Sebelum rilis publik gunakan kunci tetap yang dicadangkan secara privat. Tambahkan RANU_KEYSTORE_B64 (JKS atau PKCS12 dalam Base64), RANU_ALIAS, RANU_PASSWORD, dan bila berbeda RANU_KEY_PASSWORD ke Settings > Secrets and variables > Actions. Jangan mengunggah kunci ke Git.

## Implementasi dan uji

Scene.java menangani mesh, instancing, bayangan, pantulan, warna, kabut, kedalaman dan shader air. lake.bin memuat vertex, indeks, transformasi instans, dan data batu dari adegan asli. flight.bin berisi mesh pesawat dan burung. Keduanya merupakan data geometri siap pakai, terpisah dari kode aplikasi. Game.java menangani pergerakan, kontak, pancing dan wilayah prosedural. Hud.java menggambar dan menangani input. Lan.java menyinkronkan posisi serta pancing. LakeMusic.java menggunakan pemilih dokumen Android dan MediaPlayer.

Uji desktop dari akar proyek dengan JDK 17:

    javac -d /tmp/ranu-test java/Game.java java/Lan.java tests/Smoke.java
    java -ea -cp /tmp/ranu-test id.ranu.nativegl.Smoke

Uji mencakup 36 arah gerak, kontak, pancing dan dua pemain melalui loopback. Pratinjau 3D dirender di Mesa OpenGL ES 3.2 dengan adaptasi desktop atas panggilan Android, tanpa HUD. Kontrol sentuh, musik, FPS, dan koneksi dua HP perlu verifikasi pada Android fisik. Hasil dapat berbeda dari versi web karena skala, GPU, pemrosesan tekstur dan UI. Pemeriksaan workflow lokal menggunakan actionlint, belum dijalankan di GitHub.
