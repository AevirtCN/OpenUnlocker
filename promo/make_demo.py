# -*- coding: utf-8 -*-
"""为截图/演示生成一批“模拟被勒索”的样本文件（仅用于界面演示，不含任何真实恶意代码）。
用法: python promo/make_demo.py <目标目录>
"""
import os, random, shutil, sys

ROOT = os.path.abspath(sys.argv[1] if len(sys.argv) > 1 else "demo-data")
if os.path.exists(ROOT):
    shutil.rmtree(ROOT)
os.makedirs(ROOT, exist_ok=True)
rng = random.Random(20261217)

def w(rel, data):
    p = os.path.join(ROOT, rel)
    os.makedirs(os.path.dirname(p), exist_ok=True)
    with open(p, "wb") as f:
        f.write(data)
    return len(data)

def rnd(n):
    return rng.randbytes(n)

def entropy_file(rel, n, head=None):
    data = rnd(n)
    if head:
        data = head + data[len(head):]
    return w(rel, data)

def plain_pdf(title):
    body = ("%PDF-1.7\n%\xe2\xe3\xcf\xd3\n1 0 obj\n<< /Type /Catalog /Pages 2 0 R >>\nendobj\n"
            "2 0 obj\n<< /Type /Pages /Kids [3 0 R] /Count 1 >>\nendobj\n"
            "3 0 obj\n<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Contents 4 0 R >>\nendobj\n"
            "4 0 obj\n<< /Length 44 >>\nstream\nBT /F1 24 Tf 72 720 Td (" + title + ") Tj ET\nendstream\nendobj\n"
            "trailer\n<< /Root 1 0 R >>\n%%EOF\n").encode("latin-1")
    return body + rnd(12000)

def plain_zip(name):
    return b"PK\x03\x04\x14\x00\x00\x00\x08\x00" + name.encode() + b"\x00" * 20 + rnd(20000)

def plain_png():
    return b"\x89PNG\r\n\x1a\n\x00\x00\x00\rIHDR" + rnd(30000)

def xor(data, k=0x5A):
    return bytes(b ^ k for b in data)

# Xorist：单字节 XOR 0x5A，可被内置 xor-bruteforce 引擎真实解密
w(r"财务\2026年度预算表.xlsx.xorist", xor(plain_zip("budget-2026.xlsx")))
w(r"财务\客户对账单.xlsx.xorist", xor(plain_zip("statement.xlsx")))
w(r"财务\审计报告.pdf.xorist", xor(plain_pdf("Audit Report 2026")))
w(r"财务\签约照片.png.xorist", xor(plain_png()))
w(r"财务\HOW TO DECRYPT FILES.txt", "XORIST ransomware\nAll your files were encrypted.\nTo decrypt files contact us.\n".encode())
w(r"财务\_readme.txt", ("ATTENTION!\n\nDon't worry, you can return all your files!\n"
   "All your files like photos, databases, documents and other important are encrypted with strongest encryption.\n"
   "restore-my-files\nTo get your Personal ID send us e-mail\n").encode())

# 其他家族：高熵密文 + 勒索信
entropy_file(r"市场\活动照片_01.jpg.djvu", 420_000, b"\xd8\xdd\x9f\x3a\x71\x0c\x44\xb2")
entropy_file(r"市场\活动照片_02.jpg.djvu", 380_000, b"\x55\x91\xe2\x0a\x77\x1c\xd1\x08")
entropy_file(r"市场\宣传册.pdf.djvu", 960_000, b"\x2a\xf1\x0c\x77\x9d\x13\xbe\x40")
w(r"市场\_openme.txt", b"All your files are encrypted. restore-my-files. Write to us to get your key.\n")

entropy_file(r"法务\合同扫描件.pdf.lockbit", 780_000, b"\x7c\x31\xaa\x02\x5e\x9b\x18\xd4")
entropy_file(r"法务\合同附件.docx.lockbit", 120_000, b"\x9e\x44\x21\xc8\x0f\xa3\x66\x11")
w(r"法务\Restore-My-Files.txt", b"Your data is stolen and encrypted. Restore-My-Files. Follow the instructions to decrypt.\n")

entropy_file(r"人事\员工档案.docx.wncry", 210_000, b"\xd1\x09\x4c\xe7\x82\x1a\x55\xb0")
entropy_file(r"人事\考勤记录.xlsx.wncry", 88_000, b"\x36\xec\x71\x0d\x9a\x44\x2f\xc1")
entropy_file(r"人事\培训照片.jpg.wncry", 350_000, b"\xaf\x52\x19\xc3\x7d\x08\xe6\x44")
w(r"人事\@Please_Read_Me@.txt", b"Oops, your important files are encrypted. @Please_Read_Me@. Send $300 in Bitcoin.\n")

entropy_file(r"生产\数据库备份.sql.phobos", 1_450_000, b"\x5b\x8e\x33\xf0\x21\xcc\x79\x02")
entropy_file(r"生产\设备清单.xlsx.phobos", 64_000, b"\xc4\x1d\x96\x2a\xed\x07\x58\x93")
w(r"生产\info.txt", b"All your files are encrypted. Phobos. Follow the instructions in info.txt.\n")

entropy_file(r"设计\产品海报.psd.lockbit", 1_100_000, b"\x72\xd5\x0b\x9c\x38\xe1\xa6\x4f")
entropy_file(r"设计\LOGO.ai.lockbit", 240_000, b"\x0c\x93\xee\x61\xb8\x25\xd7\x1a")

entropy_file(r"研发\源码备份.7z.akira", 890_000, b"\xf3\x62\x0d\xb1\x4c\x87\xe9\x20")
w(r"研发\akira_readme.txt", b"Your data is encrypted by Akira. Do not contact anyone. akira_readme.txt\n")

entropy_file(r"行政\通知.docx.hive", 52_000, b"\xa7\x38\xcd\x14\x6e\x91\xf2\x05")
w(r"行政\HOW_TO_DECRYPT.txt", b"Hive ransomware. HOW_TO_DECRYPT.txt. Your network was compromised.\n")

entropy_file(r"行政\会议室安排.xlsx.babuk", 47_000, b"\x18\xcd\x70\x3e\xaa\x52\x97\xbc")
w(r"行政\HOW_TO_RECOVER_YOUR_DATA.txt", b"Babuk. HOW_TO_RECOVER_YOUR_DATA.txt. Your data is encrypted.\n")

entropy_file(r"备份\归档.zip.gdcb", 1_300_000, b"\x6d\x03\xba\x57\xe4\x19\x8f\x22")
w(r"备份\GandCrabDecrypt.txt", b"GandCrab. GandCrabDecrypt.txt. Your files are encrypted.\n")

entropy_file(r"备份\旧项目.zip.conti", 760_000, b"\x95\x2f\xc8\x03\x7a\xd4\x11\xe6")
w(r"备份\CONTI_README.txt", b"Conti. CONTI_README.txt. Your data is encrypted. readme.txt\n")

entropy_file(r"照片\团队合影.jpg.ecc", 305_000, b"\xdf\xa0\x5c\x12\x83\x4b\xee\x09")
w(r"照片\RECOVERY_KEY.txt", b"TeslaCrypt. RECOVERY_KEY.txt. Your files are encrypted.\n")

# 正常未加密文件（证明只读扫描、不会误报）
w(r"财务\报销制度.pdf", b"%PDF-1.4\n% normal document, not encrypted.\n" + b"0" * 9000)
w(r"人事\新员工手册.docx", b"PK\x03\x04" + b"normal docx placeholder " * 400)
w(r"行政\值班表.xlsx", b"PK\x03\x04" + b"normal xlsx placeholder " * 400)

total = 0; cnt = 0
for dp, dn, fn in os.walk(ROOT):
    for f in fn:
        cnt += 1
        total += os.path.getsize(os.path.join(dp, f))
print("created", cnt, "files,", round(total / 1024 / 1024, 2), "MB at", ROOT)
