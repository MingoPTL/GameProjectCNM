from pathlib import Path
import re
from docx import Document
from docx.shared import Pt, RGBColor
from docx.oxml.ns import qn

root = Path('E:/GameProjectCNM')
source = Path('C:/Users/TUF/Downloads/Loi_thoai_va_cam_xuc_Intro_Bloodwood.docx')
doc = Document(source)
paras = doc.paragraphs
tagged = {
16: '[serious] Raven Six, rescue detachment aboard. Destination: Blackthorn B-seventeen. [firm] This is a recovery mission.',
23: '[tense] This is Doctor Emma Bale. Military biological research station B-seventeen. Containment has failed. [urgent] There are people alive in the lower laboratory.',
30: '[tense] The organism has reached the forest. [firm] Do not recover the specimens. [pleading] Please... send someone for us.',
39: "[shocked] That's my sister. [worried] How old is that transmission?",
46: '[reassuring] Forty minutes. We bring them home. [firm] No samples, Bale. Quarantine stays in force.',
53: "[serious] Landing beacon is dead. Descending for a visual approach. [alert] Keep clear of the ramp. We're over the tree line.",
62: '[curious] Red lights, starboard. [uneasy] Is there a patrol below us?',
69: '[firm] Negative. No friendly units outside the perimeter.',
76: "[tense] Those aren't lights. [whispers] It's looking at us.",
85: '[shouts] Incoming! Hold on! [panicked] Right engine is on fire!',
92: '[shouts] Brace! Heads down! Bale, brace for impact!',
99: '[exhales] [strained] Mercer? Hayes? Raven Six, does anyone copy? ... [weakly] Anybody?',
108: '[tense] Doctor Emma Bale. People are alive in the lower laboratory. [pleading] Please... send someone for us.',
115: "[exhales] I'm still here, Emma. [quietly determined] I'll find you. [softly] I promise.",
}
for index, text in tagged.items():
    original = paras[index].text
    stripped = re.sub(r'\[[^\]]+\]\s*', '', text)
    assert stripped == original, (index, original, stripped)
    paras[index].text = text
    for run in paras[index].runs:
        run.bold = True
        run.font.size = Pt(12)

paras[0].text = 'Lời thoại intro Bloodwood cho ElevenLabs'
paras[1].text = 'Bản tiếng Anh có audio tags để sao chép vào Text to Speech'
paras[2].text = ('Bản này thêm chỉ dẫn giọng nói vào đủ 14 câu của file Word gốc, giữ nguyên lời tiếng Anh và cốt truyện. '
                 'Chỉ sao chép đoạn tiếng Anh in đậm bắt đầu bằng [tag] vào ô Text to Speech; không sao chép tên nhân vật, thời gian hoặc phần tiếng Việt. '
                 'Các ghi chú bên dưới giúp bạn nghe và chọn bản diễn phù hợp.')
paras[8].text = 'Cách dùng trong ElevenLabs'
paras[9].text = ('Chọn model hỗ trợ audio tags như Eleven v3 hoặc Eleven v4. Tạo riêng từng câu và chọn đúng voice cho từng vai. '
                 'Adam trong ảnh là voice, không phải model; mình đề xuất thử cho Mercer vì nhãn Dominant, Firm phù hợp vai chỉ huy. '
                 'Bale nên có giọng nam khác, Emma giọng nữ trưởng thành, Hayes giọng nam rõ và gọn. Giữ cùng một voice cho mỗi nhân vật xuyên suốt.')
paras[10].text = ('Tag đặt trong ngoặc vuông trước đoạn cần đổi cách nói. [whispers] là thì thầm, [shouts] là hét, [exhales] là thở ra. '
                  'Các tag mô tả như [tense], [pleading], [quietly determined] là lựa chọn diễn xuất của bản này, không phải danh sách lệnh cố định được bảo đảm. '
                  'Nghe thử; nếu quá diễn hoặc đọc tag thành lời, giảm tag và kiểm tra model. Không dùng SSML <break> cho v3 hoặc v4.')
paras[11].text = ('Dấu câu và dấu ba chấm gợi nhịp nghỉ, không bảo đảm số giây chính xác. Mốc thời gian bên dưới chỉ là khung dựng game. '
                  'Tạo 2 bản mỗi câu để chọn; giữ âm thanh sạch, không ghép nhạc hay tiếng nổ trong TTS. '
                  'Lưu RAVEN_01_take01 đến RAVEN_14_take01; ưu tiên WAV nếu có. Khi nhập Unity có thể chuẩn hóa về PCM mono 48 kHz. '
                  'Bản này chưa được tạo hoặc nghe thử bằng tài khoản ElevenLabs của bạn.')
paras[75].text = '01:17.5–01:22.6  •  Khung 5.1 giây  •  File RAVEN_09_take01.wav'
paras[106].text = 'RAVEN 13  EMMA BALE QUA RADIO'
paras[122].text = ('Tạo RAVEN_13 bằng cùng voice với Emma ở RAVEN_02 và RAVEN_03; đây là bản ghi cầu cứu phát lại, không phải Emma đáp lời Bale. '
                   'Với RAVEN_10, nếu khó canh thời điểm va chạm, tạo riêng “Incoming! Hold on!” và “Right engine is on fire!” rồi ghép vào cùng clip. '
                   'Không đưa chỉ dẫn tiếng nổ, radio hay động cơ vào tag của lời thoại; các lớp âm thanh đó xử lý riêng.')

# Remove the inherited Word theme title rule, while retaining the supplied layout.
for style in doc.styles:
    for border in list(style.element.iter(qn('w:pBdr'))):
        border.getparent().remove(border)
for p in doc.paragraphs:
    for border in list(p._p.iter(qn('w:pBdr'))):
        border.getparent().remove(border)
doc.styles['Title'].font.color.rgb = RGBColor(0,0,0)
doc.styles['Title'].font.size = Pt(24)
doc.add_heading('Tài liệu tham khảo chính thức', 2)
p = doc.add_paragraph('ElevenLabs Audio tags và Best practices — đối chiếu ngày 31 tháng 10 năm 2026. '
                      'Cú pháp và giới hạn model theo tài liệu; lựa chọn cảm xúc cho từng câu do người biên soạn đề xuất.')
p.paragraph_format.space_after = Pt(4)
for label, url in [
    ('Audio tags', 'https://elevenlabs.io/docs/help-center/product/core-capabilities/text-to-speech/how-do-audio-tags-work-with-eleven-v3-and-v4'),
    ('Best practices', 'https://elevenlabs.io/docs/overview/capabilities/text-to-speech/best-practices')]:
    from docx.oxml import OxmlElement
    from docx.opc.constants import RELATIONSHIP_TYPE as RT
    p = doc.add_paragraph()
    link = OxmlElement('w:hyperlink')
    link.set(qn('r:id'), p.part.relate_to(url, RT.HYPERLINK, is_external=True))
    r = OxmlElement('w:r'); t = OxmlElement('w:t'); t.text = label
    r.append(t); link.append(r); p._p.append(link)
    p.paragraph_format.space_after = Pt(2)

out = root/'Loi_thoai_Intro_Bloodwood_ElevenLabs.docx'
doc.save(out)
check = Document(out)
assert len([p for p in check.paragraphs if p.text.startswith('[')]) == 14
print('PASS: 14 tagged lines; original English wording preserved')
print(out)
