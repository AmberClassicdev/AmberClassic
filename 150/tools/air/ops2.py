import sys, re
def ops(path):
    res = {}; cur=None; lines=[]
    def flush():
        if not cur: return
        for i in range(len(lines)-1):
            if lines[i].startswith("pushstring '") and lines[i+1].startswith("pushstring '"):
                d = lines[i][12:-1]; o = lines[i+1][12:-1]
                if re.match(r'^[a-zA-Z]+Service$', d) and re.match(r'^[a-zA-Z]+$', o):
                    n = None
                    for j in range(i+2, min(len(lines), i+60)):
                        if lines[j].startswith('newarray'): n = int(lines[j].split()[1]); break
                        if lines[j].startswith("pushstring '") and re.match(r"pushstring '[a-zA-Z]+Service'", lines[j]): break
                    m = re.match(r'### (.*?) :: (.*?)  \[(.*?)\] \((.*)\)', cur)
                    res.setdefault((d, o), set()).add((n, m.group(1).split('::')[-1] + '.' + m.group(2), m.group(4)))
    for line in open(path):
        if line.startswith('###'):
            flush(); cur = line.strip(); lines = []
        else: lines.append(line.strip())
    flush()
    return res
