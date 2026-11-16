"""Real model evidence; run inside container after downloading Qwen."""
import json
import re
import time
from urllib.request import Request, urlopen

history=[]
cases=[
    ("Emma, I am scared. I keep thinking about Mercer. Can you stay with me?", {}),
    ("Who did I just tell you I was thinking about?", {}),
    ("Anh đã bật cả hai trạm. Giờ anh vào phòng thí nghiệm được chưa?", {"relays":2,"phase":"Boss","boss":"spider"}),
    ("How do I get you out now?", {"relays":2,"gate_open":True,"inside":True,"terminal_recovered":True}),
]
for index,(question,world) in enumerate(cases):
    started=time.monotonic()
    payload=json.dumps(dict(question=question,history=history,world=world)).encode()
    with urlopen(Request("http://127.0.0.1:8017/chat",data=payload,headers={"Content-Type":"application/json"}),timeout=160) as response:
        result=json.load(response)
    assert result["mode"]=="generated" and result["en"] and result["vi"]
    print(json.dumps(dict(question=question,seconds=round(time.monotonic()-started,2),**result),ensure_ascii=False),flush=True)
    # Small acceptance sample, not a general accuracy benchmark.
    assert not re.search(r"[À-ỹ]",result["en"]), "English field contains translated text"
    if index==1:
        assert "mercer" in result["en"].lower(), "Follow-up lost conversation memory"
    if index==2:
        assert any(term in result["en"].lower() for term in ("guardian","spider","boss")), "Missing locked-gate prerequisite"
    if index==3:
        assert "isolation" in result["en"].lower(), "Missing rescue location"
    history.extend([dict(role="user",content=question),dict(role="assistant",content=result["en"])])
print("EMMA_LIVE_CHAT_PASS",flush=True)
