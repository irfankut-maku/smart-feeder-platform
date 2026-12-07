"""
SmartFeeder cihaz simülatörü.

Ahırdaki Raspberry Pi gibi davranır: her pencerede yem-talebi melemelerini "sayar",
eşik aşılırsa ve refrakter süre dolduysa yem döker, olayları API'ye gönderir.
İnternet yoksa olayları kuyrukta tutar ve bağlantı gelince toplu gönderir.
Sadece Python standart kütüphanesini kullanır.

Kullanım:
    python tools/simulator/simulator.py --key sf_xxx --demo
"""
import argparse
import json
import random
import time
import urllib.error
import urllib.request
from datetime import datetime, timezone

DEFAULT_CONFIG = {"windowSeconds": 30, "demandThreshold": 5, "refractoryMinutes": 60}


def call(api, key, method, path, body=None):
    data = json.dumps(body).encode("utf-8") if body is not None else None
    req = urllib.request.Request(
        api + path, data=data, method=method,
        headers={"X-Device-Key": key, "Content-Type": "application/json"})
    with urllib.request.urlopen(req, timeout=10) as res:
        raw = res.read()
        return json.loads(raw) if raw else None


def event(kind, confidence, count):
    return {
        "type": kind,
        "confidence": confidence,
        "vocalizationCount": count,
        "occurredAt": datetime.now(timezone.utc).isoformat(),
    }


def main():
    p = argparse.ArgumentParser(description="SmartFeeder cihaz simülatörü")
    p.add_argument("--api", default="http://localhost:5192")
    p.add_argument("--key", required=True, help="Cihaz oluşturulurken verilen apiKey")
    p.add_argument("--demo", action="store_true",
                   help="Hızlı demo: pencere 6 kat kısa, refrakter dakika yerine saniye")
    args = p.parse_args()

    config, last_config_at, last_feed_at = None, 0.0, 0.0
    queue = []
    print("Simülatör başladı. Durdurmak için Ctrl+C.")

    while True:
        # Ayarları dakikada bir çek (panelden değiştirilebilir)
        if config is None or time.time() - last_config_at > 60:
            try:
                config = call(args.api, args.key, "GET", "/api/device/config")
                last_config_at = time.time()
                print("Ayarlar:", config)
            except urllib.error.HTTPError as e:
                print("Ayar alınamadı, HTTP", e.code, "(anahtar doğru mu?)")
            except urllib.error.URLError as e:
                print("Ayar alınamadı, bağlantı yok:", e.reason)
        cfg = config or DEFAULT_CONFIG

        # Bir pencerede algılanan yem-talebi melemesi sayısı ve modelin güven skoru
        count = random.randint(0, 12)
        confidence = round(random.uniform(0.55, 0.99), 2)
        refractory_s = cfg["refractoryMinutes"] * (1 if args.demo else 60)

        if random.random() < 0.03:
            queue.append(event("EmergencyLock", confidence, count))
        elif count >= cfg["demandThreshold"]:
            queue.append(event("DemandDetected", confidence, count))
            if confidence < 0.7:
                queue.append(event("FalseAlarmSuspected", confidence, count))
            elif time.time() - last_feed_at >= refractory_s:
                queue.append(event("FeedDispensed", confidence, count))
                last_feed_at = time.time()

        if queue:
            try:
                res = call(args.api, args.key, "POST", "/api/device/events", queue)
                print(f"{len(queue)} olay gönderildi: {[e['type'] for e in queue]} -> {res}")
                queue.clear()
            except urllib.error.HTTPError as e:
                print("API hatası: HTTP", e.code)
                if e.code in (400, 401):
                    queue.clear()
            except urllib.error.URLError as e:
                print(f"Bağlantı yok, {len(queue)} olay kuyrukta bekliyor: {e.reason}")

        time.sleep(cfg["windowSeconds"] / (6 if args.demo else 1))


if __name__ == "__main__":
    try:
        main()
    except KeyboardInterrupt:
        print("\nSimülatör durduruldu.")
