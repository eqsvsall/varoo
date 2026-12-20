#!/usr/bin/env bash
set -euo pipefail
sdk=${ANDROID_HOME:-../sdk}
a="$sdk/build-tools/35.0.0"
jar="$sdk/platforms/android-35/android.jar"
if [[ ! -d "$a" ]];then a="$sdk/android-15";jar="$sdk/android-35/android.jar";fi
out=$(mktemp -d)
mkdir -p "$out/classes" dist
if command -v javac >/dev/null;then
 javac -source 8 -target 8 -encoding UTF-8 -bootclasspath "$jar:$a/core-lambda-stubs.jar" -d "$out/classes" java/*.java
else
 java -jar "$sdk/ecj.jar" -8 -encoding UTF-8 -proc:none -warn:none -bootclasspath "$jar:$a/core-lambda-stubs.jar" -d "$out/classes" java/*.java
fi
"$a/d8" --lib "$jar" --min-api 26 --output "$out" "$out"/classes/id/ranu/*/*.class
"$a/aapt" package -f -S res -M AndroidManifest.xml -I "$jar" -A assets -F "$out/game.apk"
zip -qj "$out/game.apk" "$out/classes.dex"
"$a/zipalign" -f 4 "$out/game.apk" "$out/ready.apk"
key="$out/ranu.p12"
trap 'rm -f "$key"' EXIT
if [[ -n "${RANU_KEYSTORE_B64:-}" ]]; then
 printf '%s' "$RANU_KEYSTORE_B64" | tr -d '[:space:]' | base64 -d > "$key"
else
 export RANU_PASSWORD=$(openssl rand -hex 24) RANU_ALIAS=ranu
 keytool -genkeypair -keystore "$key" -storepass:env RANU_PASSWORD -alias ranu -keyalg RSA -keysize 3072 -validity 10000 -dname 'CN=Ranu Native Test'
fi
export RANU_KEY_PASSWORD="${RANU_KEY_PASSWORD:-$RANU_PASSWORD}"
"$a/apksigner" sign --ks "$key" --ks-key-alias "$RANU_ALIAS" --ks-pass env:RANU_PASSWORD --key-pass env:RANU_KEY_PASSWORD --out dist/Ranu-7.apk "$out/ready.apk"
"$a/apksigner" verify --verbose dist/Ranu-7.apk
"$a/zipalign" -c 4 dist/Ranu-7.apk
(cd dist && sha256sum Ranu-7.apk >SHA256SUMS)
python3 - <<'PY'
from zipfile import ZipFile
with ZipFile('dist/Ranu-7.apk') as apk:
    assert not apk.testzip()
    names=apk.namelist()
    assert not any(n.lower().endswith(('.html','.htm','.js','.wasm','.pck','.gd','.so')) for n in names)
    assert {'classes.dex','assets/lake.bin','assets/flight.bin','assets/water.glsl'} <= set(names)
    dex=apk.read('classes.dex')
    for bad in [b'android/webkit/', b'org/godotengine/', b'WebView']:
        assert bad not in dex
    for required in [b'android/opengl/GLES30',b'android/media/MediaPlayer',b'id/ranu/nativegl/Lake']:
        assert required in dex
    print('Native APK content check OK')
PY
