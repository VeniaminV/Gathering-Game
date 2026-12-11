REG = {}
def reg(f): REG[f.__name__] = f; return f
