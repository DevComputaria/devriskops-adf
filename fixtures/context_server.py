"""Loopback/Compose synthetic test service. No real vendor API or model inference."""
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from urllib.parse import urlsplit, parse_qs
import json
import os
class Handler(BaseHTTPRequestHandler):
    def log_message(self,*args):
        pass
    def reply(self,status,body):
        content=json.dumps(body).encode()
        self.send_response(status);self.send_header("Content-Type","application/json")
        self.send_header("Content-Length",str(len(content)));self.end_headers();self.wfile.write(content)
    def do_GET(self):
        uri=urlsplit(self.path)
        if uri.path=="/health": return self.reply(200,{"mode":"fixture"})
        if uri.path=="/agents":
            name=parse_qs(uri.query).get("name",[])
            return self.reply(200,{"error":0,"data":{"affected_items":[{"name":"lab-api","status":"active"}] if name==["lab-api"] else []}})
        if uri.path=="/v1/assets/lab-api": return self.reply(200,{"assetId":"lab-api","criticality":"high"})
        return self.reply(404,{"error":"not_found"})
    def do_POST(self):
        size=int(self.headers.get("Content-Length","0"))
        if size>8192:return self.reply(413,{})
        try: body=json.loads(self.rfile.read(size))
        except (ValueError,TypeError):return self.reply(400,{})
        if self.path=="/adf-normalized/_search":
            if body.get("size")!=0 or body.get("track_total_hits")!=1000:return self.reply(400,{})
            return self.reply(200,{"timed_out":False,"_shards":{"failed":0},"hits":{"total":{"value":2,"relation":"eq"},"hits":[]}})
        if self.path=="/v1/chat/completions":
            try: summary=json.loads(body["messages"][1]["content"]);rules=summary["ruleIds"]
            except (KeyError,ValueError,TypeError,IndexError):return self.reply(400,{})
            assert set(summary)=={"ruleIds","telemetry","context"}
            result={"recommendation":"review" if rules else "insufficient_evidence","ruleIds":rules}
            return self.reply(200,{"choices":[{"message":{"content":json.dumps(result)}}]})
        return self.reply(404,{})
if __name__=="__main__":
    ThreadingHTTPServer((os.environ.get("FIXTURE_BIND","127.0.0.1"),8090),Handler).serve_forever()
