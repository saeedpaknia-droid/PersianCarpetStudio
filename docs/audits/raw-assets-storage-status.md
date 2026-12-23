# وضعیت ذخیره‌سازی تصاویر خام

**تاریخ بررسی:** ۲۰۲۶-۱۲-۲۳  
**مخزن:** `saeedpaknia-droid/PersianCarpetStudio`  
**شاخه:** `work/carpet-training-dataset-pipeline`  
**وضعیت:** منبع اصلی دریافت و کنترل شد؛ انتقال بایت‌های تصاویر به مخزن هنوز تکمیل نشده است.

## کنترل آرشیو دریافت‌شده

- فایل منبع: `Gali.zip`
- اندازهٔ آرشیو: ۱۱٬۹۶۹٬۵۰۷ بایت
- SHA-256 آرشیو: `c6c35c05b5e2baf9d5bec1a16cc7f1e3167dff549fe81a6ef2cee72064d664fd`
- تعداد اعضای فایل: ۲۱
- تعداد BMP: ۲۱
- مجموع اندازهٔ باینری ۲۱ تصویر: ۱۱۹٬۷۸۰٬۵۹۴ بایت
- هر ۲۱ فایل با موفقیت خوانده و decode شد؛ خطای خواندن/CRC مشاهده نشد.
- ۶ تصویر اصلی Indexed/P و ۱۵ تصویر مشتق RGB هستند.

## کنترل صحت و فهرست

هش SHA-256، اندازهٔ دقیق برحسب بایت، نام اصلی فایل، ابعاد، حالت رنگ و مسیر اصلی داخل ZIP برای هر ۲۱ تصویر در `data/raw/manifest.json` ثبت شده‌اند. هش ZIP با هش ثبت‌شده در ممیزی قبلی کاملاً یکسان است.

## وضعیت انتقال GitHub

در این محیط امکان خواندن و ممیزی فایل محلی وجود دارد؛ اما ابزار متصل GitHub فعلی فقط عملیات متنی Git/Blob را در اختیار می‌گذارد و مسیر انتقال مستقیم فایل باینری محلی یا Git LFS را ارائه نمی‌کند. به همین دلیل، بایت‌های BMP به مخزن فرستاده نشده‌اند. ثبت manifest یا checksum به‌معنی ذخیره‌شدن فایل تصاویر نیست.

- تصاویر در مخزن: **۰ از ۲۱**
- فهرست تصاویر و هش‌های واقعی ثبت‌شده در مخزن: **۲۱ از ۲۱**
- وضعیت دیتاست: `source_verified_payload_not_uploaded`

هیچ تصویر جایگزین یا placeholder ساخته نشده است. اصل فایل‌ها بدون تغییر در آرشیو دریافت‌شده باقی مانده‌اند.

## مسیر استاندارد مخزن

مسیر مقصد هر فایل در فیلد `relativePath` از manifest آمده است. نام پایهٔ تصاویر حفظ می‌شود و فایل‌ها زیر پوشهٔ طرح مربوط قرار می‌گیرند.

## قواعد داده

1. تصویر مرجع Indexed/P باید بدون تغییر حفظ شود.
2. مشتق‌های RGB، شناسهٔ اصلی اندیس پالت را در خود نگه نمی‌دارند؛ نگاشت نزدیک‌ترین رنگ، برچسب بازسازی‌شده است.
3. روی دادهٔ اندیسی فقط nearest-neighbor مجاز است؛ blur، smoothing و interpolation عادی ممنوع است.
4. تمام نسخه‌های یک طرح باید در یک split پروژه‌ای بمانند تا data leakage رخ ندهد.
5. تا وقتی بایت‌های ۲۱ تصویر در GitHub ثبت و از مخزن دوباره دریافت و SHA-256 آن‌ها تأیید نشده، دیتاست ingest‌شده محسوب نمی‌شود.


## Follow-up import path (2026-12-23)

The current assistant execution environment can inspect the mounted `Gali.zip`, but outbound DNS/network access to `github.com` is unavailable. The connected GitHub actions can write text/Git metadata but do not expose a local binary-file upload or Git LFS object-upload operation. Therefore the 21 BMP payloads have **not** been uploaded by this session.

To make the remaining step reproducible without another archive upload, `training/import_raw_gali_archive.py` has been added to this branch. It validates the exact archive SHA-256, ZIP CRC, all 21 source-member names, each file's byte count/SHA-256/BMP mode/dimensions, and then (when invoked with `--push`) commits and pushes the unmodified BMP bytes. It fetches the branch and checks all 21 remote Git blobs before updating the manifest to `raw_assets_ingested_verified`.

The current manifest intentionally remains `source_verified_payload_not_uploaded`. A script being committed is not evidence that the image payloads have reached GitHub.
