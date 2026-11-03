"""Export the exact active intro dialogue, plus Vietnamese performance direction."""
from pathlib import Path
import json
from docx import Document
from docx.shared import Cm,Pt,RGBColor
from docx.oxml import OxmlElement
from docx.oxml.ns import qn

root=Path(__file__).resolve().parents[2]
cues=json.loads((root/'Assets/Resources/Intro/MissionDialogue.json').read_text(encoding='utf-8'))['cues']
notes=[
('Báo cáo nhiệm vụ trong khoang chở quân. Mercer giữ cả đội tập trung.', 'Điềm tĩnh, chắc và có kỷ luật; mức căng thẳng 2/5. Giọng chỉ huy vừa đủ nghe qua tiếng động cơ.', 'Ngắt ngắn sau “aboard” và tên điểm đến. Nhấn “recovery mission”. Hạ giọng ở cuối câu, không đọc như lời giới thiệu phim.'),
('Bản ghi cầu cứu của Emma được phát cho đội nghe. Phòng thí nghiệm đã mất kiểm soát.', 'Sợ hãi nhưng cố nói rõ; 4/5. Hơi thở gấp nhẹ, âm lượng vừa, chất giọng mệt vì đã mắc kẹt.', 'Mở đầu bằng tên và vị trí như một báo cáo khẩn. Ngắt sau “B-seventeen”. Nặng giọng ở “failed”, giữ “people alive” rõ và đầy hy vọng.'),
('Emma cảnh báo sinh vật đã thoát khỏi khu cách ly và cầu xin cứu người.', 'Cương quyết khi cảnh báo, rồi gần như vỡ giọng; 4/5. Đừng biến toàn câu thành tiếng hét.', 'Nhấn “Do not” và “specimens”. Sau “Please” dừng khoảng nửa giây, lấy hơi nhỏ rồi nói lời cầu cứu như sợ không ai còn nghe.'),
('Bale nhận ra giọng em gái. Câu hỏi bật ra trước khi anh kịp che giấu lo lắng.', 'Bàng hoàng và sốt ruột được kìm lại; 3/5. Nói trực tiếp với Mercer, không qua radio.', '“my sister” phải có sức nặng riêng. Nghỉ một nhịp ngắn, hỏi câu sau nhanh hơn một chút. Đuôi câu hướng lên nhẹ, không gào.'),
('Mercer trả lời Bale nhưng vẫn giữ nguyên lệnh cách ly và ưu tiên cứu người.', 'Trấn an có trách nhiệm, sau đó nghiêm lại; 3/5. Tự tin, không lạnh lùng vô cảm.', '“Forty minutes” gọn. “We bring them home” ấm hơn. Dừng rất ngắn trước “No samples, Bale”; nhấn “No samples” và “stays in force”.'),
('Hayes từ buồng lái báo mất đèn hiệu và hạ độ cao. Chưa phát hiện cuộc tấn công.', 'Chuyên nghiệp, cảnh giác tăng dần; 3/5. Giọng liên lạc ngắn gọn, hơi nhanh nhưng vẫn dễ hiểu.', 'Tách bốn thông báo bằng nhịp ngắn. Nhấn “dead”, “visual approach”, “clear of the ramp”. Câu cuối báo vị trí, chưa hoảng loạn.'),
('Bale nhìn thấy hai điểm đỏ dưới tán rừng qua cửa sổ bên phải.', 'Tò mò chuyển sang bất an; 3/5. Nói nhỏ hơn hội thoại trước, như sợ làm lộ vị trí.', 'Nghỉ sau “starboard”. Câu hỏi cuối vẫn có lý trí: anh đang tìm một lời giải thích bình thường cho điều vừa thấy.'),
('Mercer xác nhận không có lực lượng đồng minh ở dưới. Lời giải thích an toàn bị loại bỏ.', 'Dứt khoát, nghiêm và có chút nghi ngờ; 3/5. Âm lượng đều.', '“Negative” ngắn, chắc. Nghỉ khoảng một phần tư giây. Nhấn “No friendly units”; kết thúc thấp giọng, không thêm tiếng thở dài.'),
('Bale hiểu đó là mắt của sinh vật. Khoảnh khắc nhận ra diễn ra trước khi cầu lửa được phóng.', 'Lạnh người, sững lại; 4/5. Giọng thấp, gần như nói với chính mình rồi báo cho cả đội.', 'Chậm ở “aren’t lights”. Nghỉ rõ giữa hai câu. “It’s looking at us” nhỏ hơn, nhấn “us”; tránh cường điệu thành tiếng hét.'),
('Hayes phát hiện vật thể lao tới, rồi động cơ phải trúng đạn. Cầu lửa bay từ 82,667 đến 84 giây.', 'Báo động thật sự; 5/5. Lớn và gấp, nhưng các từ phải rõ qua tiếng nổ.', '“Incoming!” ngay đầu. “Hold on!” trước hoặc sát khoảnh khắc va chạm. Câu “Right engine is on fire!” nói sau va chạm; chừa khoảng nghỉ giữa hai phần nếu cần khi dựng.'),
('Máy bay mất ổn định. Mercer cố cứu đội hình và gọi đích danh Bale.', 'Khẩn cấp, uy lực, pha sợ hãi; 5/5. Hét ra lệnh từ ngực, không làm giọng vỡ đến mức khó hiểu.', 'Từng mệnh lệnh ngắn, dứt. “Bale” mạnh như kéo người đồng đội khỏi trạng thái sững sờ. Đẩy nhịp ở “brace for impact”.'),
('Bale tỉnh lại sau vụ rơi và gọi đồng đội. Không ai trả lời.', 'Đau, choáng và cô độc; 4/5 nhưng âm lượng thấp. Hơi thở nặng, cổ họng khô.', 'Hai tên đầu là hai lần gọi riêng. “does anyone copy?” cố giữ tác phong quân nhân. Nghỉ khoảng một giây trước “Anybody?”; câu cuối nhỏ, yếu và tuyệt vọng hơn.'),
('Radio phát lại bản cầu cứu của Emma. Đây là đoạn ghi âm lặp, không phải cô đang trả lời Bale.', 'Giữ đúng chất giọng, độ mệt và nỗi sợ của RAVEN_02 và RAVEN_03; 4/5.', 'Có thể dựng từ các câu đã thu của Emma nếu khớp tự nhiên, hoặc thu riêng cùng sắc thái. Không thêm sự nhẹ nhõm hay phản ứng với vụ rơi. Hiệu ứng radio làm ở hậu kỳ.'),
('Bale nghe bản ghi và tự hứa sẽ tìm Emma. Không có liên lạc trực tiếp giữa hai người.', 'Mệt và đau nhưng quyết tâm trở lại; 3/5. Riêng tư, chân thành, ấm hơn câu gọi đồng đội.', 'Nghỉ nhẹ sau “Emma”. Nhấn “find you” vừa đủ. “I promise” chậm, chắc và nhỏ, như một lời thề giữ cho chính mình.')
]
doc=Document();sec=doc.sections[0];sec.page_width=Cm(21);sec.page_height=Cm(29.7)
sec.top_margin=Cm(1.8);sec.bottom_margin=Cm(1.8);sec.left_margin=Cm(2);sec.right_margin=Cm(2)
for name in ['Normal','Title','Subtitle','Heading 1','Heading 2','Heading 3']:
 s=doc.styles[name];s.font.name='Arial';s.font.color.rgb=RGBColor(0,0,0)
 s.paragraph_format.space_after=Pt(6)
doc.styles['Normal'].font.size=Pt(10.5);doc.styles['Normal'].paragraph_format.line_spacing=1.12
doc.styles['Title'].font.size=Pt(25)
doc.styles['Heading 1'].font.size=Pt(17);doc.styles['Heading 2'].font.size=Pt(13)
header=sec.header.paragraphs[0];header.text='BLOODWOOD SURVIVAL   •   VOICE RECORDING SCRIPT';header.style='Normal';header.runs[0].font.size=Pt(8)
footer=sec.footer.paragraphs[0];footer.alignment=2;footer.add_run('Trang ')
field=OxmlElement('w:fldSimple');field.set(qn('w:instr'),'PAGE');footer._p.append(field)
doc.add_paragraph('Kịch bản lồng tiếng intro Bloodwood Survival','Title')
doc.add_paragraph('Bản thu dành cho người lồng tiếng', 'Subtitle')
doc.add_paragraph('Tài liệu gồm toàn bộ 14 lời thoại đang dùng trong intro máy bay Raven Six, lấy trực tiếp từ MissionDialogue.json. Thu phần tiếng Anh; phần tiếng Việt giúp hiểu nghĩa và diễn cảm. Đây là kịch bản intro hiện tại, không bao gồm thoại của các chương chưa được triển khai.')
doc.add_heading('Nhân vật và sắc thái giọng',1)
for title,body in [
('Christian Bale','Trung sĩ và anh trai của Emma. Giọng nam trưởng thành, kiềm chế; đi từ lo cho em gái đến sợ hãi, mất mát và quyết tâm. 5 câu: 04, 07, 09, 12, 14.'),
('Nathan Mercer','Đại úy chỉ huy đội cứu hộ. Có uy tín, trấn an nhưng giữ kỷ luật; chỉ hét khi nguy hiểm trực tiếp. 4 câu: 01, 05, 08, 11.'),
('Emma Bale','Tiến sĩ sinh học đang mắc kẹt tại B-17. Rõ ràng và có trách nhiệm dù kiệt sức, sợ hãi. 3 câu: 02, 03, 13; câu 13 là radio phát lại.'),
('Owen Hayes','Trung úy phi công. Cách nói liên lạc chính xác; chuyển nhanh từ kiểm soát sang báo động. 2 câu: 06, 10.')]:
 p=doc.add_paragraph();p.add_run(title+'  ').bold=True;p.add_run(body)
doc.add_heading('Cách thu và giao file',1)
doc.add_paragraph('Thu riêng mỗi câu, giữ nguyên lời tiếng Anh. Xuất WAV PCM mono 48 kHz; gửi bản thu khô, không nhạc, không tiếng radio và không vang phòng. Đặt tên RAVEN_01_take01.wav đến RAVEN_14_take01.wav; có thể gửi hai cách diễn mỗi câu.')
doc.add_paragraph('Các mốc thời gian là cửa sổ dựng hiện tại khi xem bình thường. Chừa một ít khoảng lặng đầu và cuối ở bản gốc; bản đưa vào game sẽ cắt gọn. Nếu lời thu dài hơn khung, báo lại để chỉnh dựng thay vì ép giọng nói nhanh thiếu tự nhiên. Click của người chơi sẽ cắt lời đang phát và sang cảnh kế tiếp.')
doc.add_paragraph('Quy ước mức căng thẳng: 1 là bình tĩnh, 3 là cảnh giác hoặc kìm nén, 5 là nguy hiểm tức thời. Đây là mức cảm xúc, không phải yêu cầu tăng âm lượng đến méo tiếng. “Raven Six” đọc Raven six; “B-seventeen” đọc bee seventeen. Giữ cách phát âm tên riêng thống nhất giữa các vai.')

def timecode(t):return f'{int(t)//60:02d}:{int(t)%60:02d}'
for page in range(5):
 doc.add_page_break();doc.add_heading(['Lên đường và tín hiệu cầu cứu','Mối liên hệ và tiếp cận khu rừng','Ánh mắt dưới tán rừng','Cuộc tấn công và người sống sót','Tín hiệu lặp và lời hứa'][page],1)
 for index in range(page*3,min(page*3+3,len(cues))):
  cue=cues[index];context,emotion,direction=notes[index]
  doc.add_heading(cue['id'].replace('_',' ')+'  '+cue['speaker'].split(' / ')[0],2)
  p=doc.add_paragraph(f"{timecode(cue['start'])}–{timecode(cue['end'])}  •  Khung {cue['end']-cue['start']:g} giây  •  File {cue['id']}_take01.wav")
  p.runs[0].font.size=Pt(9)
  p=doc.add_paragraph();run=p.add_run(cue['text']);run.bold=True;run.font.size=Pt(12)
  for label,value in [('Nghĩa tiếng Việt',cue['textVi']),('Tình huống',context),('Cảm xúc',emotion),('Cách diễn',direction)]:
   p=doc.add_paragraph();p.add_run(label+': ').bold=True;p.add_run(value)
   p.paragraph_format.space_after=Pt(4)
 if page==4:
  doc.add_heading('Ghi chú cho người dựng âm thanh',2)
  doc.add_paragraph('RAVEN_10 cần chia nhịp quanh cú va chạm ở giây 84. Cửa sổ bay mới chỉ dài 1,333 giây, nhưng các mốc thoại khác vẫn giữ nguyên. Emma trong RAVEN_13 là bản ghi: không dựng như cuộc hội thoại trực tiếp với Bale. Hiệu ứng radio, tiếng nổ và tiếng động cơ được ghép riêng sau khi duyệt giọng.')
  doc.add_paragraph('Sau khi thu, gửi thư mục WAV theo mã câu. Giữ lại bản gốc chưa xử lý để cân tiếng, cắt khoảng lặng và đồng bộ phụ đề theo độ dài thực tế.')
out=root/'Loi_thoai_va_cam_xuc_Intro_Bloodwood.docx';doc.save(out)
# Exact dialogue preservation is checked independently of page-layout QA.
loaded=Document(out);text='\n'.join(p.text for p in loaded.paragraphs)
assert all(text.count(c['text'])==1 for c in cues)
assert all(c['textVi'] in text for c in cues)
print(out);print('14 exact English lines and 14 Vietnamese translations verified')
