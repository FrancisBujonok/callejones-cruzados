"""Lo que comparten foto_feria.py y foto_carteles.py (para no repetir codigo): ruidos, desgaste y pelo."""
import sys, os
import numpy as np
_argv = sys.argv; _ph = _argv[3]; _aqui = os.path.dirname(os.path.abspath(__file__))
sys.argv = ["foto_feria.py", _argv[1], _ph, _aqui, _aqui]
from foto_feria import noise, step, usado, pelo
sys.argv = _argv


def pelo_rect(h, w, seed): n = max(h, w); return pelo(n, seed)[:h, :w]
